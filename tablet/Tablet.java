package cz.fotokronika.tablet;

import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.hardware.Camera;
import android.os.*;
import android.speech.*;
import android.view.*;
import android.webkit.*;
import android.widget.*;
import java.util.concurrent.*;
import org.json.JSONObject;
import com.google.zxing.*;
import com.google.zxing.common.HybridBinarizer;
import com.google.zxing.qrcode.QRCodeReader;

@SuppressWarnings("deprecation")
public class Tablet extends Activity {
    static final String ORIGIN = "https://fotokronika.invalid";
    final ExecutorService pool = Executors.newFixedThreadPool(6);
    SharedPreferences prefs;
    WebView web;
    Camera camera;
    SpeechRecognizer speech;
    PermissionRequest audio;
    Deck deck;
    boolean listening, testing;
    /** Tmavé pozadí úvodních obrazovek, aby na tabletu neoslňovaly. */
    static final int DARK = 0xff16201c;
    int attempts;

    public void onCreate(Bundle state) {
        super.onCreate(state);
        getWindow().getDecorView().setBackgroundColor(DARK);
        getWindow().setStatusBarColor(DARK);
        getWindow().setNavigationBarColor(DARK);
        getWindow().getDecorView().setOnApplyWindowInsetsListener((v,i) -> {
            v.setPadding(i.getSystemWindowInsetLeft(),i.getSystemWindowInsetTop(),i.getSystemWindowInsetRight(),i.getSystemWindowInsetBottom());
            return i.consumeSystemWindowInsets();
        });
        prefs = getSharedPreferences("pc", MODE_PRIVATE);
        deck = new Deck(this);
        if (prefs.contains("code")) connect(prefs.getString("code",""));
        else home("Na počítači otevřete Nastavení → Připojit tablet.\nObě zařízení připojte ke stejné domácí síti.");
    }

    void home(String message) {
        LinearLayout l = new LinearLayout(this);
        l.setOrientation(LinearLayout.VERTICAL);
        l.setGravity(Gravity.CENTER);
        l.setBackgroundColor(DARK);
        TextView t = new TextView(this);
        t.setGravity(Gravity.CENTER);
        t.setTextSize(24);
        t.setTextColor(0xffd6e4dc);
        t.setText("Fotokronika\n\n" + message + "\n");
        l.addView(t);
        if (prefs.contains("code")) button(l,"Připojit znovu",v -> connect(prefs.getString("code","")));
        button(l,"Načíst QR kód z počítače",v -> {
            if (allowed("CAMERA")) scan();
            else requestPermissions(new String[]{"android.permission.CAMERA"},1);
        });
        if (speechAvailable()) {
            button(l,"Vyzkoušet české diktování", v -> {
                String service = googleSpeech() != null ? "Google" : "Služba Androidu";
                new AlertDialog.Builder(this).setTitle("Zkouška mikrofonu")
                    .setMessage("Řekněte třeba „Výlet na hory“. Text se neuloží do alba."
                        + " " + service + " může zpracovat hlas přes internet.")
                    .setNegativeButton("Zpět", null)
                    .setPositiveButton("Začít", (dialog,which) -> { testing = true; listen(); }).show();
            });
        } else {
            TextView note = new TextView(this);
            note.setTextSize(18);
            note.setTextColor(0xffb8c4be);
            note.setText("V tabletu chybí služba řeči. Diktování přes PC vyžaduje nastavenou AI.");
            l.addView(note);
        }
        ScrollView scroll = new ScrollView(this);
        scroll.setFillViewport(true);
        scroll.setBackgroundColor(DARK);
        scroll.addView(l);
        setContentView(scroll);
    }

    ComponentName googleSpeech() {
        Intent service = new Intent(RecognitionService.SERVICE_INTERFACE);
        for (String pkg : new String[]{"com.google.android.googlequicksearchbox", "com.google.android.tts"}) {
            for (android.content.pm.ResolveInfo result : getPackageManager().queryIntentServices(service.setPackage(pkg),0)) {
                android.content.pm.ServiceInfo info = result.serviceInfo;
                if (info != null && info.exported && info.enabled && pkg.equals(info.packageName))
                    return new ComponentName(pkg,info.name);
            }
        }
        return null;
    }

    boolean speechAvailable() {
        return SpeechRecognizer.isRecognitionAvailable(this);
    }

    void button(LinearLayout l, String title, View.OnClickListener action) {
        Button b = new Button(this);
        b.setText(title); b.setTextSize(20); b.setAllCaps(false); b.setOnClickListener(action);
        l.addView(b);
    }

    boolean allowed(String permission) {
        return checkSelfPermission("android.permission."+permission) == PackageManager.PERMISSION_GRANTED;
    }
    public void onRequestPermissionsResult(int code,String[] names,int[] results) {
        if (code == 1) {
            if (allowed("CAMERA")) scan(); else home("Pro načtení kódu povolte fotoaparát.");
        } else if (code == 2) {
            if (allowed("RECORD_AUDIO")) listen(); else spoken("","Povolte mikrofon v nastavení Androidu.");
        } else if (audio != null) {
            if (allowed("RECORD_AUDIO")) audio.grant(new String[]{PermissionRequest.RESOURCE_AUDIO_CAPTURE});
            else audio.deny();
            audio = null;
        }
    }

    void scan() {
        SurfaceView preview = new SurfaceView(this);
        preview.getHolder().addCallback(new SurfaceHolder.Callback() {
            public void surfaceCreated(SurfaceHolder h) {
                try {
                    camera = Camera.open();
                    Camera.Parameters p = camera.getParameters();
                    if (p.getSupportedFocusModes().contains("continuous-picture")) {
                        p.setFocusMode("continuous-picture"); camera.setParameters(p);
                    }
                    Camera.CameraInfo info = new Camera.CameraInfo();
                    Camera.getCameraInfo(0,info);
                    camera.setDisplayOrientation((info.orientation+360-getWindowManager().getDefaultDisplay().getRotation()*90)%360);
                    camera.setPreviewDisplay(h);
                    camera.startPreview();
                    camera.setOneShotPreviewCallback(Tablet.this::decode);
                } catch (Exception e) { closeCamera(); home("Fotoaparát není dostupný."); }
            }
            public void surfaceChanged(SurfaceHolder h,int f,int w,int height) {}
            public void surfaceDestroyed(SurfaceHolder h) { closeCamera(); }
        });
        setContentView(preview);
    }
    void closeCamera() {
        if (camera != null) { camera.release(); camera = null; }
    }
    void decode(byte[] data,Camera c) {
        if (c != camera) return;
        Camera.Size s = c.getParameters().getPreviewSize();
        pool.execute(() -> {
            try {
                LuminanceSource y = new PlanarYUVLuminanceSource(data,s.width,s.height,0,0,s.width,s.height,false);
                String code = new QRCodeReader().decode(new BinaryBitmap(new HybridBinarizer(y))).getText();
                runOnUiThread(() -> { if (c == camera) { closeCamera(); connect(code); } });
            } catch (Exception e) {
                runOnUiThread(() -> { if (c == camera) c.setOneShotPreviewCallback(this::decode); });
            }
        });
    }

    void connect(String code) {
        int attempt = ++attempts;
        TextView msg = new TextView(this);
        msg.setTextSize(24); msg.setGravity(Gravity.CENTER); msg.setText("Připojuji k počítači…");
        msg.setBackgroundColor(DARK); msg.setTextColor(0xffd6e4dc); setContentView(msg);
        pool.execute(() -> {
            try {
                Connection pc = new Connection(code);
                if (code.substring(code.lastIndexOf('|')+1).length() == 48) {
                    String saved = code.substring(0,code.lastIndexOf('|')+1)+pc.request("/pair","POST","{}");
                    pc = new Connection(saved);
                    prefs.edit().putString("code",saved).commit();
                }
                pc.request("/api/state","GET",null);
                Connection ready = pc;
                runOnUiThread(() -> { if (attempt == attempts && !isFinishing()) display(ready); });
            } catch (Exception e) {
                runOnUiThread(() -> home("Spojení se nezdařilo. Zkontrolujte Wi-Fi a Fotokroniku na PC.\nPokud kód vypršel, vytvořte na PC nový."));
            }
        });
    }

    void display(Connection pc) {
        Connection.cacheDir = new java.io.File(getCacheDir(), "fotky");
        pool.execute(() -> Connection.prune(400L * 1024 * 1024)); // mezipaměť fotek nejvýše 400 MB
        WebView view = web = new WebView(this);
        view.getSettings().setJavaScriptEnabled(true);
        view.getSettings().setDomStorageEnabled(true);
        view.getSettings().setAllowFileAccess(false);
        view.getSettings().setAllowContentAccess(false);
        view.getSettings().setCacheMode(WebSettings.LOAD_NO_CACHE);
        view.setKeepScreenOn(true);
        view.setWebViewClient(new WebViewClient() {
            public void onPageFinished(WebView w,String url) {
                if (!url.equals(ORIGIN+"/")) return;
                w.evaluateJavascript("typeof boot === 'function' && typeof updateView === 'function' && typeof tabletRequest === 'function'", result -> {
                    if (web != w || !"false".equals(result)) return;
                    android.content.pm.PackageInfo provider = WebView.getCurrentWebViewPackage();
                    String name = provider == null ? "Chrome nebo Android System WebView"
                        : provider.applicationInfo.loadLabel(getPackageManager()).toString();
                    web = null;
                    home("Rozhraní se nenačetlo. V Obchodě Play aktualizujte " + name + " a připojte se znovu.");
                    w.destroy();
                });
            }
            public boolean shouldOverrideUrlLoading(WebView w,WebResourceRequest r) { return true; }
            public WebResourceResponse shouldInterceptRequest(WebView w,WebResourceRequest r) {
                String url = r.getUrl().toString();
                if (url.startsWith(ORIGIN+"/")) try { return pc.resource(url.substring(ORIGIN.length())); }
                catch (Exception e) {
                    if (r.isForMainFrame()) runOnUiThread(() -> home("Počítač neodpovídá."));
                }
                return new WebResourceResponse("text/plain","UTF-8",null);
            }
        });
        view.setWebChromeClient(new WebChromeClient() {
            public void onPermissionRequest(PermissionRequest r) {
                String origin = r.getOrigin().toString();
                if (!(origin.equals(ORIGIN) || origin.equals(ORIGIN+"/")) || !java.util.Arrays.asList(r.getResources()).contains(PermissionRequest.RESOURCE_AUDIO_CAPTURE)) { r.deny(); return; }
                if (allowed("RECORD_AUDIO")) r.grant(new String[]{PermissionRequest.RESOURCE_AUDIO_CAPTURE});
                else { audio = r; requestPermissions(new String[]{"android.permission.RECORD_AUDIO"},3); }
            }
            public void onPermissionRequestCanceled(PermissionRequest r) { if (r == audio) audio = null; }
        });
        view.addJavascriptInterface(new Object() {
            @JavascriptInterface public boolean offline() { return false; } // kompatibilita se starším PC
            @JavascriptInterface public boolean google() { return googleSpeech() != null; }
            @JavascriptInterface public boolean available() { return speechAvailable(); }
            @JavascriptInterface public void start() { runOnUiThread(Tablet.this::listen); }
            @JavascriptInterface public void stop() { runOnUiThread(() -> { if (speech != null) speech.stopListening(); }); }
            @JavascriptInterface public void labels(String text) {} // kompatibilita
            @JavascriptInterface public void image(int slot,String rgba) {
                if (slot < 0 || slot > 5) return;
                try {
                    byte[] data = android.util.Base64.decode(rgba,android.util.Base64.DEFAULT);
                    if (data.length == 80*80*4) deck.images[slot] = data;
                } catch (IllegalArgumentException ignored) {}
            }
            @JavascriptInterface public void request(int id,String path,String method,String body) {
                if (!path.startsWith("/api/")) return;
                pool.execute(() -> {
                    String answer;
                    try { answer = JSONObject.quote(pc.request(path,method,body)) + ",null"; }
                    catch (Exception e) { answer = "null,"+JSONObject.quote(e.getClass()==java.io.IOException.class ? e.getMessage() : "Počítač neodpovídá. Zkontrolujte připojení."); }
                    String js = "tabletAnswer("+id+","+answer+")";
                    runOnUiThread(() -> { if (web == view) view.evaluateJavascript(js,null); });
                });
            }
        },"Fotokronika");
        setContentView(view);
        view.requestFocus();
        view.loadUrl(ORIGIN+"/");
        deck.check();
    }

    void js(String code) { if (web != null) web.evaluateJavascript(code,null); }
    void spoken(String text,String error) {
        listening = false;
        if (speech != null) { speech.destroy(); speech = null; }
        if (testing) {
            testing = false;
            home(error.isEmpty() ? "Tablet rozpoznal řeč.\n„" + text + "“"
                : error + "\nPo spárování můžete použít přepis přes PC s AI.");
            return;
        }
        js("tabletSpoken("+JSONObject.quote(text)+","+JSONObject.quote(error)+")");
    }
    void listen() {
        if (!allowed("RECORD_AUDIO")) { requestPermissions(new String[]{"android.permission.RECORD_AUDIO"},2); return; }
        try {
            listening = true;
            if (testing) {
                LinearLayout test = new LinearLayout(this);
                test.setGravity(Gravity.CENTER);
                button(test,"Mluvte česky…  ■ Zastavit",v -> { if (speech != null) speech.stopListening(); });
                setContentView(test);
            }
            ComponentName google = googleSpeech();
            speech = google == null ? SpeechRecognizer.createSpeechRecognizer(this)
                : SpeechRecognizer.createSpeechRecognizer(this, google);
            speech.setRecognitionListener(new RecognitionListener() {
                public void onReadyForSpeech(Bundle p) {}
                public void onBeginningOfSpeech() {}
                public void onRmsChanged(float v) {}
                public void onBufferReceived(byte[] b) {}
                public void onEndOfSpeech() {}
                public void onPartialResults(Bundle b) {}
                public void onEvent(int e,Bundle b) {}
                public void onError(int e) {
                    String msg;
                    switch (e) {
                        case SpeechRecognizer.ERROR_NETWORK:
                        case SpeechRecognizer.ERROR_NETWORK_TIMEOUT: msg = "Zkontrolujte připojení k internetu."; break;
                        case SpeechRecognizer.ERROR_INSUFFICIENT_PERMISSIONS: msg = "Povolte mikrofon v nastavení Androidu."; break;
                        case SpeechRecognizer.ERROR_AUDIO: msg = "Mikrofon je obsazený nebo nedostupný."; break;
                        case SpeechRecognizer.ERROR_LANGUAGE_NOT_SUPPORTED:
                        case SpeechRecognizer.ERROR_LANGUAGE_UNAVAILABLE: msg = "Služba nemá k dispozici češtinu."; break;
                        default: msg = "Řeč se nepodařilo přepsat. Zkuste to znovu.";
                    }
                    spoken("",msg);
                }
                public void onResults(Bundle b) {
                    java.util.List<String> a = b.getStringArrayList(SpeechRecognizer.RESULTS_RECOGNITION);
                    if (a == null || a.isEmpty()) onError(0); else spoken(a.get(0),"");
                }
            });
            speech.startListening(new Intent(RecognizerIntent.ACTION_RECOGNIZE_SPEECH)
                .putExtra(RecognizerIntent.EXTRA_LANGUAGE_MODEL,RecognizerIntent.LANGUAGE_MODEL_FREE_FORM)
                .putExtra(RecognizerIntent.EXTRA_PREFER_OFFLINE,false)
                .putExtra(RecognizerIntent.EXTRA_LANGUAGE,"cs-CZ"));
        } catch (Exception e) { spoken("","Přepis v tabletu není dostupný."); }
    }
    public void onResume() { super.onResume(); if (web != null) deck.check(); }
    public void onWindowFocusChanged(boolean focused) {
        super.onWindowFocusChanged(focused);
        if (focused && web != null) deck.check();
    }
    public void onPause() {
        if (listening) spoken("","Diktování přerušeno.");
        js("if(typeof R!=='undefined' && R.on) recStop()");
        deck.close(); super.onPause();
    }
    public void onBackPressed() {
        if (testing) spoken("","Zkouška zastavena.");
        else if (camera != null) { closeCamera(); home("Načtěte kód z nastavení Fotokroniky."); }
        else if (web != null) js("tabletBack()");
        else super.onBackPressed();
    }
    public void onDestroy() {
        closeCamera(); deck.destroy();
        if (web != null) { web.destroy(); web = null; }
        pool.shutdown(); super.onDestroy();
    }
}
