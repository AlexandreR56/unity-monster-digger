# Based on Idle Egg Tycoon's editor relay. Only the requested project is targeted.
param([Parameter(Mandatory=$true)][string]$ProjectPath,
      [ValidateSet('discover','refresh','dialogs')][string]$Action='discover', [int]$EditorPid=0)
$ErrorActionPreference='Stop'
if ($Action -eq 'discover') {
    $target=[IO.Path]::GetFullPath($ProjectPath).TrimEnd('\','/')
    $found=@(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | ForEach-Object {
        $commandLine=[string]$_.CommandLine
        $match=[regex]::Match($commandLine,'(?i)-projectpath\s+(?:"([^"]+)"|(\S+))')
        if ($match.Success) {
            $candidate=$match.Groups[1].Value+$match.Groups[2].Value
            if ([IO.Path]::GetFullPath($candidate).TrimEnd('\','/') -eq $target -and $commandLine -notmatch '(?i)-assetImportWorker|-name\s+"?AssetImportWorker') {
                [pscustomobject]@{pid=$_.ProcessId; batch=($commandLine -match '(?i)-batchmode')}
            }
        }
    })
    ConvertTo-Json -InputObject $found -Compress
    exit 0
}
Add-Type @'
using System;using System.Text;using System.Runtime.InteropServices;
public static class BuildWindows {
 public delegate bool EnumProc(IntPtr h,IntPtr l);
 [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc c,IntPtr l);
 [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr h,EnumProc c,IntPtr l);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern IntPtr GetMenu(IntPtr h);
 [DllImport("user32.dll")] public static extern int GetMenuItemCount(IntPtr m);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetMenuString(IntPtr m,uint p,StringBuilder s,int n,uint f);
 [DllImport("user32.dll")] public static extern IntPtr GetSubMenu(IntPtr m,int p);
 [DllImport("user32.dll")] public static extern uint GetMenuItemID(IntPtr m,int p);
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr w,uint m,IntPtr wp,IntPtr lp);
}
'@
[void][BuildWindows]::EnumWindows({param($h,$unused)
    [uint32]$owner=0;[void][BuildWindows]::GetWindowThreadProcessId($h,[ref]$owner)
    if ($owner -ne $EditorPid -or ![BuildWindows]::IsWindowVisible($h)) {return $true}
    $title=[Text.StringBuilder]::new(2048);[void][BuildWindows]::GetWindowText($h,$title,2048)
    if ($Action -eq 'refresh') {
        $menu=[BuildWindows]::GetMenu($h)
        for($i=0;$i -lt [BuildWindows]::GetMenuItemCount($menu);$i++) {
            $name=[Text.StringBuilder]::new(256);[void][BuildWindows]::GetMenuString($menu,$i,$name,256,1024)
            if ($name.ToString().Replace('&','') -ne 'Assets') {continue}
            $sub=[BuildWindows]::GetSubMenu($menu,$i)
            for($j=0;$j -lt [BuildWindows]::GetMenuItemCount($sub);$j++) {
                $item=[Text.StringBuilder]::new(256);[void][BuildWindows]::GetMenuString($sub,$j,$item,256,1024)
                if ($item.ToString().Split("`t")[0].Replace('&','') -eq 'Refresh') {
                    [void][BuildWindows]::PostMessage($h,273,[IntPtr][BuildWindows]::GetMenuItemID($sub,$j),[IntPtr]::Zero)
                }
            }
        }
    } elseif ($title.ToString() -eq 'Build failure' -or $title.ToString() -eq 'Scene(s) Have Been Modified') {
        # Only routine build dialogs of this project's editor, during an explicit build job.
        $script:button=if($title.ToString() -eq 'Build failure'){'OK'}else{'Save'}
        [void][BuildWindows]::EnumChildWindows($h,{param($child,$arg)
            $label=[Text.StringBuilder]::new(256);[void][BuildWindows]::GetWindowText($child,$label,256)
            if($label.ToString() -eq $script:button) {
                [void][BuildWindows]::PostMessage($child,245,[IntPtr]::Zero,[IntPtr]::Zero)
            }
            return $true
        },[IntPtr]::Zero)
    }
    return $true
},[IntPtr]::Zero)
