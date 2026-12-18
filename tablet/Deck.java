package cz.fotokronika.tablet;

import android.app.PendingIntent;
import android.content.*;
import android.graphics.*;
import android.hardware.usb.*;
import android.os.Build;
import android.widget.Toast;
import java.nio.*;
import java.util.concurrent.TimeoutException;

// Protokol Mini: https://github.com/abcminiuser/python-elgato-streamdeck/blob/master/src/StreamDeck/Devices/StreamDeckMini.py
final class Deck extends BroadcastReceiver {
    static final String PERMISSION = "cz.fotokronika.tablet.USB";
    final Tablet activity;
    final UsbManager usb;
    volatile String labels = "";
    volatile UsbDeviceConnection current;
    boolean asked;

    Deck(Tablet a) {
        activity = a;
        usb = (UsbManager)a.getSystemService(Context.USB_SERVICE);
        IntentFilter filter = new IntentFilter(PERMISSION);
        filter.addAction(UsbManager.ACTION_USB_DEVICE_ATTACHED);
        filter.addAction(UsbManager.ACTION_USB_DEVICE_DETACHED);
        if (Build.VERSION.SDK_INT >= 33) a.registerReceiver(this,filter,Context.RECEIVER_NOT_EXPORTED);
        else a.registerReceiver(this,filter);
    }

    public void onReceive(Context c,Intent i) {
        if (UsbManager.ACTION_USB_DEVICE_DETACHED.equals(i.getAction())) { close(); asked = false; }
        if (activity.web != null && activity.hasWindowFocus()) check();
    }

    void check() {
        if (usb == null || current != null) return;
        for (UsbDevice d : usb.getDeviceList().values()) {
            if (d.getVendorId()!=0x0fd9 || (d.getProductId()!=0x63 && d.getProductId()!=0x90)) continue;
            if (!usb.hasPermission(d)) {
                if (!asked) {
                    asked = true;
                    usb.requestPermission(d,PendingIntent.getBroadcast(activity,0,new Intent(PERMISSION).setPackage(activity.getPackageName()),PendingIntent.FLAG_IMMUTABLE));
                }
                return;
            }
            for (int i=0;i<d.getInterfaceCount();i++) {
                UsbInterface hid = d.getInterface(i);
                if (hid.getInterfaceClass()!=UsbConstants.USB_CLASS_HID) continue;
                for (int j=0;j<hid.getEndpointCount();j++) {
                    UsbEndpoint in = hid.getEndpoint(j);
                    if (in.getDirection()!=UsbConstants.USB_DIR_IN || in.getType()!=UsbConstants.USB_ENDPOINT_XFER_INT) continue;
                    UsbDeviceConnection conn = usb.openDevice(d);
                    if (conn == null) return;
                    current = conn;
                    new Thread(() -> run(conn,hid,in),"Stream Deck Mini").start();
                    return;
                }
            }
        }
    }

    void run(UsbDeviceConnection conn,UsbInterface hid,UsbEndpoint in) {
        UsbRequest request = new UsbRequest();
        try {
            if (!conn.claimInterface(hid,true) || !request.initialize(conn,in)) return;
            ByteBuffer report = ByteBuffer.allocateDirect(in.getMaxPacketSize());
            boolean[] down = new boolean[6];
            String[] last = new String[6];
            if (!request.queue(report)) return;
            while (current == conn) {
                String[] keys = labels.split("[|]",-1);
                if (keys.length == 6) for (int k=0;k<6 && current==conn;k++) {
                    if (!keys[k].equals(last[k])) { paint(conn,hid,k,keys[k]); last[k]=keys[k]; }
                }
                try { if (conn.requestWait(180)==null) return; }
                catch (TimeoutException e) { continue; }
                if (report.position()>=7 && report.get(0)==1) for (int i=0;i<6;i++) {
                    boolean pressed = report.get(i+1)!=0;
                    int slot = i;
                    if (pressed && !down[i]) activity.runOnUiThread(() -> {
                        if (current==conn) activity.js("tabletKey("+slot+")");
                    });
                    down[i]=pressed;
                }
                report.clear();
                if (!request.queue(report)) return;
            }
        } catch (RuntimeException ignored) {
        } finally {
            request.close();
            conn.close();
            activity.runOnUiThread(() -> {
                if (current==conn) {
                    current=null;
                    Toast.makeText(activity,"Stream Deck není dostupný.",Toast.LENGTH_LONG).show();
                }
            });
        }
    }

    void paint(UsbDeviceConnection conn,UsbInterface hid,int key,String label) {
        Bitmap bitmap = Bitmap.createBitmap(80,80,Bitmap.Config.ARGB_8888);
        Canvas canvas = new Canvas(bitmap);
        canvas.drawColor(label.isEmpty()?Color.BLACK:label.equals("Stop")?0xffba3030:0xff116254);
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setColor(Color.WHITE); p.setTextAlign(Paint.Align.CENTER); p.setTextSize(21);
        if (p.measureText(label)>76) p.setTextSize(21*76/p.measureText(label));
        canvas.drawText(label,40,47,p);
        ByteBuffer bmp = ByteBuffer.allocate(19254).order(ByteOrder.LITTLE_ENDIAN);
        bmp.putShort((short)0x4d42).putInt(19254).putInt(0).putInt(54).putInt(40).putInt(80).putInt(80)
            .putShort((short)1).putShort((short)24).putInt(0).putInt(19200);
        bmp.position(54);
        for (int y=0;y<80;y++) for (int x=0;x<80;x++) {
            int c = bitmap.getPixel(79-y,x);
            bmp.put((byte)c).put((byte)(c>>8)).put((byte)(c>>16));
        }
        bitmap.recycle();
        for (int offset=0;offset<bmp.capacity() && current==conn;offset+=1008) {
            byte[] packet = new byte[1024];
            int length = Math.min(1008,bmp.capacity()-offset);
            packet[0]=2; packet[1]=1; packet[2]=(byte)(offset/1008);
            packet[4]=(byte)(length<1008?1:0); packet[5]=(byte)(key+1);
            System.arraycopy(bmp.array(),offset,packet,16,length);
            if (conn.controlTransfer(0x21,9,0x202,hid.getId(),packet,1024,500)!=1024) return;
        }
    }
    void close() { current=null; }
    void destroy() { close(); activity.unregisterReceiver(this); }
}
