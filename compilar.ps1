# Compila Dragoncito.exe con el compilador que ya trae Windows. Los sonidos quedan dentro del .exe.
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $d = $PSScriptRoot
& "$fw\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 "/out:$d\Dragoncito.exe" "/win32icon:$d\src\dragon.ico" /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll (Get-ChildItem "$d\sonidos" -Filter *.wav | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }) (Get-ChildItem "$d\src" -Filter *.cs | ForEach-Object FullName)
exit $LASTEXITCODE