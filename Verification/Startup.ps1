$ErrorActionPreference = 'Stop'
$bin = Join-Path (Split-Path $PSScriptRoot) 'bin\Release'
$exe = Join-Path $bin 'DVLD.exe'
$process = Start-Process -FilePath $exe -WorkingDirectory $bin -PassThru
try {
    $deadline = (Get-Date).AddSeconds(30)
    do {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) { throw 'DVLD exited during startup.' }
        if ($process.MainWindowTitle -eq 'frmLogin' -and $process.Responding) {
            Write-Output 'PASS DVLD.exe opened a responsive login window.'
            return
        }
    } while ((Get-Date) -lt $deadline)
    throw 'The DVLD login window did not appear within 30 seconds.'
} finally {
    if (!$process.HasExited) {
        [void]$process.CloseMainWindow()
        if (!$process.WaitForExit(5000)) { $process.Kill() }
    }
    $process.Dispose()
}
