param([string]$MenuPath = "Assets/Refresh", [string]$ProjectName = (Split-Path -Leaf (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path), [string]$ExecuteMethod = "", [string]$LogName = "editor-asset-authoring", [switch]$EnableGraphics)
$ErrorActionPreference = "Stop"

# Invoke a named native menu in the target editor. No focus changes or keyboard input.
$window = @(Get-Process Unity -ErrorAction SilentlyContinue | Where-Object {
    $_.MainWindowTitle -like "*$ProjectName*" -and $_.MainWindowHandle -ne 0
})
if ($window.Count -eq 0 -and $ExecuteMethod) {
    # When the project is closed, author its assets natively in batch mode. This
    # invokes only the requested editor method, never a build or Play Mode.
    $projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
    $versionLine = Get-Content (Join-Path $projectRoot "ProjectSettings/ProjectVersion.txt") | Where-Object { $_ -match '^m_EditorVersion: ' }
    $version = $versionLine.Substring("m_EditorVersion: ".Length).Trim()
    $editor = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
    if (-not (Test-Path $editor)) { throw "Unity $version executable is unavailable" }
    if ($LogName -notmatch '^[a-zA-Z0-9_-]+$') { throw "Invalid authoring log name" }
    $logPath = Join-Path $projectRoot "Temp/$LogName.log"
    New-Item -ItemType Directory -Force (Join-Path $projectRoot "Temp") | Out-Null
    Write-Output "Unity native asset authoring: $ExecuteMethod; log: $logPath"
    # Wait for this editor, not its descendant tree: licensing/compiler helpers
    # can outlive it and leave Start-Process -Wait blocked after Unity has exited.
    $editorArguments = @('-batchmode', '-projectPath', "`"$projectRoot`"", '-executeMethod', $ExecuteMethod, '-quit', '-logFile', "`"$logPath`"")
    if (-not $EnableGraphics) { $editorArguments = @('-nographics') + $editorArguments }
    $process = Start-Process -FilePath $editor -ArgumentList $editorArguments -PassThru
    $null = $process.Handle
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "Unity asset authoring failed ($($process.ExitCode)); see $logPath" }
    Write-Output "Unity asset authoring completed. No Play Mode or build launched."
    exit 0
}
if ($window.Count -ne 1) { throw "Expected exactly one $ProjectName editor window" }
$native = @'
[DllImport("user32.dll")] public static extern IntPtr GetMenu(IntPtr window);
[DllImport("user32.dll")] public static extern int GetMenuItemCount(IntPtr menu);
[DllImport("user32.dll", CharSet=CharSet.Unicode)]
public static extern int GetMenuString(IntPtr menu, uint item, System.Text.StringBuilder text, int max, uint flags);
[DllImport("user32.dll")] public static extern IntPtr GetSubMenu(IntPtr menu, int item);
[DllImport("user32.dll")] public static extern uint GetMenuItemID(IntPtr menu, int item);
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, uint message, IntPtr param, IntPtr data);
'@
$api = Add-Type -MemberDefinition $native -Name AssetRefreshMenu -Namespace Brototo -PassThru
$menu = $api::GetMenu($window[0].MainWindowHandle)
$segments = $MenuPath.Split("/")
for ($segmentIndex = 0; $segmentIndex -lt $segments.Length; $segmentIndex++) {
    $segment = $segments[$segmentIndex]
    $found = $false
    for ($index = 0; $index -lt $api::GetMenuItemCount($menu); $index++) {
        $label = New-Object System.Text.StringBuilder 256
        $null = $api::GetMenuString($menu, $index, $label, 256, 1024)
        $name = $label.ToString().Replace("&", "").Split("`t")[0].Trim()
        if ($name -ne $segment) { continue }
        $found = $true
        if ($segmentIndex -lt $segments.Length - 1) { $menu = $api::GetSubMenu($menu, $index) }
        else {
            $command = $api::GetMenuItemID($menu, $index)
            if (-not $api::PostMessage($window[0].MainWindowHandle, 273, [IntPtr]$command, [IntPtr]::Zero)) {
                throw "Unity did not accept the menu command"
            }
            Write-Output "Unity menu requested: $MenuPath"
            exit 0
        }
        break
    }
    if (-not $found) { throw "Unity menu is unavailable: $segment" }
}
