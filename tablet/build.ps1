# Spustit z kořene repozitáře. Závislosti viz README.md.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path .).Path
$sdk = Join-Path $root 'obj/android'
$tools = Join-Path $sdk 'android-15'
$jar = Join-Path $sdk 'android-35/android.jar'
$out = Join-Path $sdk ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path "$out/classes" -Force | Out-Null
New-Item -ItemType Directory -Path bin -Force | Out-Null
function Assert-BuildStep { if ($LASTEXITCODE) { throw "Chyba sestavení $LASTEXITCODE" } }
$files = Get-ChildItem tablet/*.java | Select-Object -ExpandProperty FullName
java -jar "$sdk/ecj.jar" -1.8 -encoding UTF-8 -proc:none -classpath "$jar;$sdk/qr.jar" -d "$out/classes" $files
Assert-BuildStep
Push-Location "$out/classes"
try { tar.exe -acf "$out/classes.zip" cz; Assert-BuildStep } finally { Pop-Location }
java -cp "$tools/lib/d8.jar" com.android.tools.r8.D8 --min-api 26 --lib $jar --output $out "$out/classes.zip" "$sdk/qr.jar"
Assert-BuildStep
& "$tools/aapt.exe" package -f -M tablet/AndroidManifest.xml -S tablet/res -I $jar -F "$out/unsigned.apk"
Assert-BuildStep
Push-Location $out
try { & "$tools/aapt.exe" add unsigned.apk classes.dex; Assert-BuildStep } finally { Pop-Location }
& "$tools/zipalign.exe" -f 4 "$out/unsigned.apk" "$out/aligned.apk"
Assert-BuildStep
$key = "$sdk/test.p12"
if (!(Test-Path $key)) {
    [guid]::NewGuid().ToString('N') | Set-Content "$sdk/test.pass" -Encoding ascii
    keytool -genkeypair -alias tablet -keystore $key -storepass:file "$sdk/test.pass" -keyalg RSA -keysize 2048 -validity 3650 -dname "CN=Fotokronika test"
    Assert-BuildStep
}
java -jar "$tools/lib/apksigner.jar" sign --ks $key --ks-pass "file:$sdk/test.pass" --out bin/Fotokronika.apk "$out/aligned.apk"
Assert-BuildStep
java -jar "$tools/lib/apksigner.jar" verify --verbose bin/Fotokronika.apk
Assert-BuildStep
