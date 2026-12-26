package cz.fotokronika.tablet;

import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.security.*;
import java.security.cert.*;
import javax.net.ssl.*;
import android.webkit.WebResourceResponse;

// Přístup jen k hostiteli z QR. Ověření přesného certifikátu před odesláním klíče.
final class Connection {
    final String base, pin;
    final SSLSocketFactory factory;
    private String secret;
    private String error(String text) {
        try { return new org.json.JSONObject(text).getString("error"); }
        catch (Exception e) { return "Počítač požadavek odmítl."; }
    }

    Connection(String code) throws Exception {
        String[] parts = code.split("[|]");
        if (parts.length != 4 || !"FK1".equals(parts[0]) || !parts[1].matches("[0-9.]{7,15}")
            || !InetAddress.getByName(parts[1]).isSiteLocalAddress() || !parts[2].matches("[A-F0-9]{64}")
            || !parts[3].matches("[A-F0-9]{48}|[A-F0-9]{64}")) throw new IOException();
        base = "https://" + parts[1] + ":48732";
        pin = parts[2];
        secret = parts[3];
        SSLContext ssl = SSLContext.getInstance("TLS");
        ssl.init(null, new TrustManager[]{new X509TrustManager() {
            public X509Certificate[] getAcceptedIssuers() { return new X509Certificate[0]; }
            public void checkClientTrusted(X509Certificate[] chain, String type) throws CertificateException { throw new CertificateException(); }
            public void checkServerTrusted(X509Certificate[] chain, String type) throws CertificateException {
                try {
                    byte[] digest = MessageDigest.getInstance("SHA-256").digest(chain[0].getEncoded());
                    StringBuilder actual = new StringBuilder();
                    for (byte b : digest) actual.append(String.format("%02X", b & 255));
                    if (!pin.contentEquals(actual)) throw new CertificateException();
                } catch (GeneralSecurityException ex) { throw new CertificateException(ex); }
            }
        }}, null);
        factory = ssl.getSocketFactory();
    }

    private HttpsURLConnection open(String path, String method, String body) throws IOException {
        if (!path.startsWith("/") || path.contains("\\") || path.contains("\n") || path.contains("\r")) throw new IOException();
        HttpsURLConnection c = (HttpsURLConnection)new URL(base + path).openConnection(Proxy.NO_PROXY);
        c.setSSLSocketFactory(factory);
        c.setHostnameVerifier((host, session) -> host.equals(c.getURL().getHost())); // identitu zajišťuje otisk z QR
        c.setInstanceFollowRedirects(false);
        c.setConnectTimeout(6000);
        c.setReadTimeout(120000);
        c.setUseCaches(false);
        c.setRequestProperty("Authorization", "Bearer " + secret);
        c.setRequestMethod(method);
        if (body != null) {
            c.setDoOutput(true);
            c.setRequestProperty("Content-Type", "application/json");
            try (OutputStream out = c.getOutputStream()) { out.write(body.getBytes(StandardCharsets.UTF_8)); }
        }
        return c;
    }

    WebResourceResponse resource(String path) throws IOException {
        // HiPad má 3 GB RAM. Stejná delší strana jako na displeji a na TV.
        if (path.startsWith("/api/image?path="))
            path = "/api/thumb?size=1920&" + path.substring("/api/image?".length());
        File saved = null;
        if (cacheDir != null && path.startsWith("/api/thumb?")) { // náhledy a zmenšené fotky se ukládají na disk tabletu
            try {
                byte[] key = MessageDigest.getInstance("SHA-1").digest((base + path).getBytes(StandardCharsets.UTF_8));
                StringBuilder name = new StringBuilder();
                for (byte b : key) name.append(String.format("%02x", b & 255));
                saved = new File(cacheDir, name.toString());
            } catch (GeneralSecurityException ignored) {}
            if (saved != null && saved.isFile() && saved.length() > 0) {
                saved.setLastModified(System.currentTimeMillis());
                return new WebResourceResponse("image/jpeg", null, new FileInputStream(saved));
            }
        }
        HttpsURLConnection c = open(path, "GET", null);
        String type = c.getContentType();
        if (c.getResponseCode() != 200 || type == null) throw new IOException();
        if (saved != null && type.startsWith("image/")) {
            ByteArrayOutputStream data = new ByteArrayOutputStream();
            try (InputStream input = c.getInputStream()) {
                byte[] buf = new byte[16384];
                for (int n; (n = input.read(buf)) != -1;) data.write(buf, 0, n);
            }
            try {
                cacheDir.mkdirs();
                File tmp = new File(cacheDir, saved.getName() + ".tmp");
                try (FileOutputStream out = new FileOutputStream(tmp)) { data.writeTo(out); }
                if (!tmp.renameTo(saved)) tmp.delete();
            } catch (IOException ignored) {} // bez uložení se fotka jen zobrazí
            return new WebResourceResponse(type.split(";")[0], null, new ByteArrayInputStream(data.toByteArray()));
        }
        return new WebResourceResponse(type.split(";")[0], type.startsWith("image/") ? null : "UTF-8", c.getInputStream());
    }

    /** Mezipaměť obrázků na tabletu; nejstarší soubory se mažou, aby nepřesáhla limit. */
    static File cacheDir;
    static void prune(long limit) {
        File[] files = cacheDir == null ? null : cacheDir.listFiles();
        if (files == null) return;
        long total = 0;
        for (File f : files) total += f.length();
        if (total <= limit) return;
        java.util.Arrays.sort(files, (a, b) -> Long.compare(a.lastModified(), b.lastModified()));
        for (File f : files) { if (total <= limit * 3 / 4) break; total -= f.length(); f.delete(); }
    }

    String request(String path, String method, String body) throws IOException {
        HttpsURLConnection c = open(path, method, method.equals("GET") ? null : body);
        int status = c.getResponseCode();
        try (InputStream input = status == 200 ? c.getInputStream() : c.getErrorStream()) {
            ByteArrayOutputStream data = new ByteArrayOutputStream();
            byte[] buf = new byte[8192];
            if (input != null) for (int n; (n = input.read(buf)) != -1;) data.write(buf, 0, n);
            String text = data.toString("UTF-8");
            if (status != 200) throw new IOException(status == 401 ? "Spárujte tablet znovu." :
                error(text));
            return text;
        } finally { c.disconnect(); }
    }
}
