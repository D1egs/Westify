$ErrorActionPreference='Stop'
$env:BLOOD_CPU='x86-64'
New-Item -ItemType Directory out -Force | Out-Null
if(Test-Path .test/b/bin/blood.exe){
 $env:Path="$PWD\.test\b\bin;$PWD\.test\llvm\bin;$env:Path"
}
Push-Location core
try {
 blood check
 if($LASTEXITCODE){throw 'check failed'}
 blood test --engine vm
 if($LASTEXITCODE){throw 'test failed'}
 blood build core --emit cdylib -o ../out/QueueCore.dll
 if($LASTEXITCODE){throw 'build failed'}
} finally {Pop-Location}
$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fw\csc.exe" /nologo /target:winexe /platform:x64 /out:out\Westify.exe /win32icon:app.ico /resource:docs\logo.png,logo /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /resource:Window.xaml,ui /resource:theme\Styles.xaml,styles /resource:theme\Colors.xaml,colors *.cs
if($LASTEXITCODE){throw 'C# failed'}
Compress-Archive -Force -Path out/Westify.exe,out/QueueCore.dll,LICENSE,README.md,theme -DestinationPath Westify-win-x64.zip
