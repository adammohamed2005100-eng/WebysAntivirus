package com.webyswebsites.webysantivirus;

import android.app.Activity;
import android.content.Intent;
import android.database.Cursor;
import android.graphics.Color;
import android.net.Uri;
import android.os.Bundle;
import android.provider.OpenableColumns;
import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.security.MessageDigest;
import java.util.Locale;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public final class MainActivity extends Activity {
    private static final int PICK_FILE = 41;
    private static final int MAX_SCAN_BYTES = 25 * 1024 * 1024;
    private final ExecutorService worker = Executors.newSingleThreadExecutor();
    private TextView result;
    private Button scanButton;

    @Override
    public void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        buildScreen();
    }

    @Override
    protected void onDestroy() {
        worker.shutdownNow();
        super.onDestroy();
    }

    private void buildScreen() {
        ScrollView scroll = new ScrollView(this);
        LinearLayout page = new LinearLayout(this);
        page.setOrientation(LinearLayout.VERTICAL);
        page.setPadding(dp(24), dp(28), dp(24), dp(24));
        page.setBackgroundColor(Color.rgb(246, 248, 251));

        TextView brand = new TextView(this);
        brand.setText("WEBY'S ANTIVIRUS");
        brand.setTextColor(Color.rgb(24, 91, 125));
        brand.setTextSize(13);
        brand.setTypeface(null, 1);
        page.addView(brand);

        TextView title = new TextView(this);
        title.setText("Android File Check");
        title.setTextColor(Color.rgb(28, 39, 51));
        title.setTextSize(28);
        title.setTypeface(null, 1);
        LinearLayout.LayoutParams titleParams = params(-1, -2);
        titleParams.topMargin = dp(8);
        page.addView(title, titleParams);

        TextView intro = new TextView(this);
        intro.setText("Choose a file to check it with Weby's local detection rules. Your file stays on this device.");
        intro.setTextColor(Color.rgb(76, 88, 101));
        intro.setTextSize(15);
        LinearLayout.LayoutParams introParams = params(-1, -2);
        introParams.topMargin = dp(10);
        page.addView(intro, introParams);

        scanButton = new Button(this);
        scanButton.setText("Choose a file to scan");
        LinearLayout.LayoutParams buttonParams = params(-1, -2);
        buttonParams.topMargin = dp(22);
        page.addView(scanButton, buttonParams);
        scanButton.setOnClickListener(v -> chooseFile());

        result = new TextView(this);
        result.setText("No file selected yet.");
        result.setTextColor(Color.rgb(28, 39, 51));
        result.setTextSize(14);
        result.setPadding(dp(14), dp(14), dp(14), dp(14));
        result.setBackgroundColor(Color.WHITE);
        LinearLayout.LayoutParams resultParams = params(-1, -2);
        resultParams.topMargin = dp(16);
        page.addView(result, resultParams);

        TextView limits = new TextView(this);
        limits.setText("This beta scans one file you select (up to 25 MB). It checks for the harmless EICAR test signature and a few suspicious script patterns. A warning is not proof a file is malicious, and a clean result does not prove a file is safe. It cannot scan every app or file on Android.");
        limits.setTextColor(Color.rgb(96, 105, 116));
        limits.setTextSize(13);
        limits.setPadding(0, dp(18), 0, 0);
        page.addView(limits);

        scroll.addView(page);
        setContentView(scroll);
    }

    private void chooseFile() {
        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        intent.setType("*/*");
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        startActivityForResult(intent, PICK_FILE);
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode == PICK_FILE && resultCode == RESULT_OK && data != null && data.getData() != null) {
            Uri uri = data.getData();
            scanButton.setEnabled(false);
            result.setText("Scanning the selected file on this device…");
            worker.execute(() -> {
                ScanResult scan = scan(uri);
                runOnUiThread(() -> {
                    result.setText(scan.message);
                    scanButton.setEnabled(true);
                });
            });
        }
    }

    private ScanResult scan(Uri uri) {
        try (InputStream input = getContentResolver().openInputStream(uri);
             ByteArrayOutputStream output = new ByteArrayOutputStream()) {
            if (input == null) return new ScanResult("Could not open that file.");
            byte[] buffer = new byte[8192];
            int count;
            while ((count = input.read(buffer)) != -1) {
                if (output.size() + count > MAX_SCAN_BYTES) {
                    return new ScanResult("File exceeds the 25 MB beta limit. It was not scanned.");
                }
                output.write(buffer, 0, count);
            }
            byte[] bytes = output.toByteArray();
            String sha256 = sha256(bytes);
            String content = new String(bytes, java.nio.charset.StandardCharsets.ISO_8859_1)
                    .toLowerCase(Locale.ROOT);
            String name = displayName(uri);
            String flag = detect(content);
            if (flag != null) {
                return new ScanResult("CHECK NEEDED\n" + name + "\nRule: " + flag
                        + "\nSHA-256: " + sha256
                        + "\nThis rule-based warning needs human review; it is not a confirmed malware verdict.");
            }
            return new ScanResult("No beta rule matched\n" + name
                    + "\nSHA-256: " + sha256
                    + "\nThis does not prove the file is safe.");
        } catch (Exception ex) {
            return new ScanResult("Scan stopped: " + ex.getMessage());
        }
    }

    private String detect(String text) {
        if (text.contains("x5o!p%@ap[4\\pzx54(p^)7cc)7}$eicar-standard-antivirus-test-file!$h+h*")) {
            return "EICAR antivirus test signature (a harmless test string)";
        }
        if (text.contains("powershell -enc") || text.contains("invoke-expression")
                || text.contains("frombase64string(") || text.contains("runtime.getruntime().exec(")
                || text.contains("cmd.exe /c") || text.contains("curl http") && text.contains("| sh")) {
            return "suspicious command or script pattern";
        }
        return null;
    }

    private String displayName(Uri uri) {
        try (Cursor cursor = getContentResolver().query(uri, null, null, null, null)) {
            if (cursor != null && cursor.moveToFirst()) {
                int index = cursor.getColumnIndex(OpenableColumns.DISPLAY_NAME);
                if (index >= 0) return cursor.getString(index);
            }
        } catch (Exception ignored) { }
        return "Selected file";
    }

    private String sha256(byte[] bytes) throws Exception {
        byte[] digest = MessageDigest.getInstance("SHA-256").digest(bytes);
        StringBuilder value = new StringBuilder();
        for (byte b : digest) value.append(String.format(Locale.ROOT, "%02x", b & 0xff));
        return value.toString();
    }

    private LinearLayout.LayoutParams params(int width, int height) {
        return new LinearLayout.LayoutParams(width, height);
    }

    private int dp(int value) {
        return (int) (value * getResources().getDisplayMetrics().density + 0.5f);
    }

    private static final class ScanResult {
        final String message;
        ScanResult(String message) { this.message = message; }
    }
}
