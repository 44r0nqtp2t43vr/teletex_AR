package com.teletex.ble;

import android.app.Activity;
import android.bluetooth.BluetoothAdapter;
import android.bluetooth.BluetoothDevice;
import android.bluetooth.BluetoothGatt;
import android.bluetooth.BluetoothGattCallback;
import android.bluetooth.BluetoothGattCharacteristic;
import android.bluetooth.BluetoothGattService;
import android.bluetooth.BluetoothManager;
import android.bluetooth.le.BluetoothLeScanner;
import android.bluetooth.le.ScanCallback;
import android.bluetooth.le.ScanResult;
import android.util.Log;

import com.unity3d.player.UnityPlayer;

import java.nio.charset.StandardCharsets;
import java.util.UUID;

public class BleManager {
    private static final String TAG = "BleManager";

    private static final String DEVICE_NAME = "Nano33IoT";
    private static final UUID SERVICE_UUID = UUID.fromString("19B10000-E8F2-537E-4F6C-D104768A1214");
    private static final UUID CHAR_UUID = UUID.fromString("19B10001-E8F2-537E-4F6C-D104768A1214");

    private final Activity activity;
    private BluetoothAdapter bluetoothAdapter;
    private BluetoothLeScanner scanner;
    private BluetoothGatt bluetoothGatt;
    private BluetoothGattCharacteristic writeCharacteristic;

    public BleManager(Activity activity) {
        this.activity = activity;
    }

    public void initialize() {
        BluetoothManager bluetoothManager =
                (BluetoothManager) activity.getSystemService(Activity.BLUETOOTH_SERVICE);

        if (bluetoothManager == null) {
            sendUnity("BluetoothManager null");
            return;
        }

        bluetoothAdapter = bluetoothManager.getAdapter();
        if (bluetoothAdapter == null) {
            sendUnity("BluetoothAdapter null");
            return;
        }

        scanner = bluetoothAdapter.getBluetoothLeScanner();
        sendUnity("BLE initialized");
    }

    public void startScan() {
        if (scanner == null) {
            sendUnity("Scanner null");
            return;
        }

        sendUnity("Scanning...");
        scanner.startScan(scanCallback);
    }

    public void writeCommand(String command) {
        if (bluetoothGatt == null || writeCharacteristic == null) {
            sendUnity("Not connected / characteristic missing");
            return;
        }

        writeCharacteristic.setValue(command.getBytes(StandardCharsets.UTF_8));
        boolean ok = bluetoothGatt.writeCharacteristic(writeCharacteristic);
        sendUnity("Write attempt: " + command + " result=" + ok);
    }

    public void disconnect() {
        if (bluetoothGatt != null) {
            bluetoothGatt.disconnect();
            bluetoothGatt.close();
            bluetoothGatt = null;
        }
        writeCharacteristic = null;
        sendUnity("Disconnected");
    }

    private final ScanCallback scanCallback = new ScanCallback() {

    @Override
public void onScanFailed(int errorCode) {
    sendUnity("Scan failed: " + errorCode);
}
        @Override
        public void onScanResult(int callbackType, ScanResult result) {
            BluetoothDevice device = result.getDevice();
            if (device == null) return;

            String name = device.getName();
            String addr = device.getAddress();

            sendUnity("Saw device: " + name + " / " + addr);

            if (name != null && DEVICE_NAME.equals(name)) {
                scanner.stopScan(this);
                sendUnity("Found device: " + name);
                bluetoothGatt = device.connectGatt(activity, false, gattCallback);
            }
        }
        // @Override
        // public void onScanResult(int callbackType, ScanResult result) {
        //     BluetoothDevice device = result.getDevice();
        //     if (device == null || device.getName() == null) return;

        //     if (DEVICE_NAME.equals(device.getName())) {
        //         scanner.stopScan(this);
        //         sendUnity("Found device: " + device.getName());
        //         bluetoothGatt = device.connectGatt(activity, false, gattCallback);
        //     }
        // }
    };

    private final BluetoothGattCallback gattCallback = new BluetoothGattCallback() {
        @Override
        public void onConnectionStateChange(BluetoothGatt gatt, int status, int newState) {
            if (newState == android.bluetooth.BluetoothProfile.STATE_CONNECTED) {
                sendUnity("Connected");
                gatt.discoverServices();
            } else if (newState == android.bluetooth.BluetoothProfile.STATE_DISCONNECTED) {
                sendUnity("Disconnected");
            }
        }

        @Override
        public void onServicesDiscovered(BluetoothGatt gatt, int status) {
            BluetoothGattService service = gatt.getService(SERVICE_UUID);
            if (service == null) {
                sendUnity("Service not found");
                return;
            }

            writeCharacteristic = service.getCharacteristic(CHAR_UUID);
            if (writeCharacteristic == null) {
                sendUnity("Characteristic not found");
                return;
            }

            sendUnity("Ready to write");
        }
    };

    private void sendUnity(String message) {
        Log.d(TAG, message);
        UnityPlayer.UnitySendMessage("HapticsManager", "OnBleEvent", message);
    }
}

//OLD
// import android.bluetooth.*;
// import android.bluetooth.le.*;
// import android.content.Context;
// import android.util.Log;
// import java.util.UUID;

// public class BleManager {

//     private BluetoothAdapter adapter;
//     private BluetoothGatt bluetoothGatt;
//     private Context context;
//     private boolean isConnecting = false;

//     public BleManager(Context ctx) {
//         context = ctx;
//         BluetoothManager manager = (BluetoothManager) ctx.getSystemService(Context.BLUETOOTH_SERVICE);
//         if (manager != null) {
//             adapter = manager.getAdapter();
//         }
//     }

//     public void startScan() {
//         if (adapter == null || !adapter.isEnabled()) {
//             Log.e("BLE", "Bluetooth adapter not available or disabled.");
//             return;
//         }
//         BluetoothLeScanner scanner = adapter.getBluetoothLeScanner();
//         if (scanner != null) {
//             scanner.startScan(scanCallback);
//             Log.d("BLE", "Scan started...");
//         }
//     }

//     private final ScanCallback scanCallback = new ScanCallback() {
//         @Override
//         public void onScanResult(int callbackType, ScanResult result) {
//             BluetoothDevice device = result.getDevice();
//             String deviceName = device.getName();

//             // Check for your specific Nano33IoT hardware
//             if (deviceName != null && deviceName.equals("Nano33IoT")) {
//                 if (!isConnecting) {
//                     isConnecting = true;
//                     Log.d("BLE", "Nano33IoT found! Stopping scan and connecting...");
                    
//                     // Stop scanning immediately to prevent StackOverflow during connection
//                     BluetoothLeScanner scanner = adapter.getBluetoothLeScanner();
//                     if (scanner != null) scanner.stopScan(scanCallback);

//                     device.connectGatt(context, false, gattCallback);
//                 }
//             }
//         }
//     };

//     private final BluetoothGattCallback gattCallback = new BluetoothGattCallback() {
//         @Override
//         public void onConnectionStateChange(BluetoothGatt gatt, int status, int newState) {
//             if (newState == BluetoothProfile.STATE_CONNECTED) {
//                 Log.d("BLE", "Connected to GATT server.");
//                 bluetoothGatt = gatt;
//                 gatt.discoverServices();
//             } else if (newState == BluetoothProfile.STATE_DISCONNECTED) {
//                 Log.d("BLE", "Disconnected from GATT server.");
//                 isConnecting = false;
//                 bluetoothGatt = null;
//             }
//         }

//         @Override
//         public void onServicesDiscovered(BluetoothGatt gatt, int status) {
//             if (status == BluetoothGatt.GATT_SUCCESS) {
//                 Log.d("BLE", "Services discovered successfully.");
//             }
//         }
//     };

//     public void sendData(String serviceUUID, String charUUID, byte[] data) {
//         if (bluetoothGatt == null) {
//             Log.e("BLE", "Cannot send data: BluetoothGatt is null.");
//             return;
//         }

//         try {
//             BluetoothGattService service = bluetoothGatt.getService(UUID.fromString(serviceUUID));
//             if (service == null) return;

//             BluetoothGattCharacteristic characteristic = service.getCharacteristic(UUID.fromString(charUUID));
//             if (characteristic == null) return;

//             characteristic.setValue(data);
//             bluetoothGatt.writeCharacteristic(characteristic);
//             Log.d("BLE", "Haptic data sent to: " + charUUID);
//         } catch (Exception e) {
//             Log.e("BLE", "Error sending data: " + e.getMessage());
//         }
//     }
// }