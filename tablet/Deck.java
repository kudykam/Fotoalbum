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
    volatile byte[][] images = new byte[6][];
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
            if (d.getVendorId()!=0x0fd9 || (d.getProductId()!=0x63 && d.getProductId()!=0x90 && d.getProductId()!=0xb3)) continue;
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
                UsbEndpoint out = null;
                for (int j=0;j<hid.getEndpointCount();j++) {
                    UsbEndpoint e = hid.getEndpoint(j);
                    if (e.getDirection()==UsbConstants.USB_DIR_OUT && e.getType()==UsbConstants.USB_ENDPOINT_XFER_INT) out = e;
                }
                for (int j=0;j<hid.getEndpointCount();j++) {
                    UsbEndpoint in = hid.getEndpoint(j);
                    if (in.getDirection()!=UsbConstants.USB_DIR_IN || in.getType()!=UsbConstants.USB_ENDPOINT_XFER_INT) continue;
                    UsbEndpoint output = out;
                    UsbDeviceConnection conn = usb.openDevice(d);
                    if (conn == null) return;
                    current = conn;
                    new Thread(() -> run(conn,hid,in,output),"Stream Deck Mini").start();
                    return;
                }
            }
        }
    }

    void run(UsbDeviceConnection conn,UsbInterface hid,UsbEndpoint in,UsbEndpoint out) {
        UsbRequest request = new UsbRequest();
        try {
            if (!conn.claimInterface(hid,true) || !request.initialize(conn,in)) return;
            ByteBuffer report = ByteBuffer.allocateDirect(in.getMaxPacketSize());
            boolean[] down = new boolean[6];
            byte[][] last = new byte[6][];
            if (!request.queue(report)) return;
            while (current == conn) {
                byte[][] keys = images;
                for (int k=0;k<6 && current==conn;k++) {
                    byte[] image = keys[k];
                    if (image != null && image != last[k] && paint(conn,hid,out,k,image)) last[k]=image;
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

    /** Obrázek 80×80 v RGBA (z kreslení tlačítek v rozhraní, stejné jako na PC). */
    boolean paint(UsbDeviceConnection conn,UsbInterface hid,UsbEndpoint out,int key,byte[] rgba) {
        ByteBuffer bmp = ByteBuffer.allocate(19254).order(ByteOrder.LITTLE_ENDIAN);
        bmp.putShort((short)0x4d42).putInt(19254).putInt(0).putInt(54).putInt(40).putInt(80).putInt(80)
            .putShort((short)1).putShort((short)24).putInt(0).putInt(19200);
        bmp.position(54);
        for (int y=0;y<80;y++) for (int x=0;x<80;x++) {
            int o = (x*80+(79-y))*4;
            bmp.put(rgba[o+2]).put(rgba[o+1]).put(rgba[o]);
        }
        for (int offset=0;offset<bmp.capacity() && current==conn;offset+=1008) {
            byte[] packet = new byte[1024];
            int length = Math.min(1008,bmp.capacity()-offset);
            packet[0]=2; packet[1]=1; packet[2]=(byte)(offset/1008);
            packet[4]=(byte)(length<1008?1:0); packet[5]=(byte)(key+1);
            System.arraycopy(bmp.array(),offset,packet,16,length);
            boolean sent = false;
            if (out != null) sent = conn.bulkTransfer(out,packet,1024,500)==1024;
            if (!sent) sent = conn.controlTransfer(0x21,9,0x202,hid.getId(),packet,1024,500)==1024;
            if (!sent) return false;
        }
        return current==conn;
    }
    void close() { current=null; }
    void destroy() { close(); activity.unregisterReceiver(this); }
}
