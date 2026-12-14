# Drives a running TEST DATA copy of the app through Windows UI Automation:
# no mouse movement and no change of focus, so it can run beside other work.
# It refuses any window whose title does not say TEST DATA (see tests/README.md).
#
#   .\tests\ui\uia.ps1 text                      what the screen says
#   .\tests\ui\uia.ps1 invoke 'Save & calculate' press a button (add -Index n for the nth)
#   .\tests\ui\uia.ps1 set 'e.g. jdelacruz' admin type into a field found by its placeholder
#   .\tests\ui\uia.ps1 edits                     list every text field and its value
#   .\tests\ui\uia.ps1 find 'Approve'             anything whose name contains it, on screen or not
param([string]$Action, [string]$Arg1, [string]$Arg2 = "", [int]$Index = 0)
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$A = [System.Windows.Automation.AutomationElement]
$T = [System.Windows.Automation.TreeScope]
$proc = Get-Process PAYROLLSystemApp -ErrorAction Stop | Where-Object { $_.MainWindowTitle -like '*TEST DATA*' } | Select-Object -First 1
if (-not $proc) { throw 'No TEST DATA window' }
$win = $A::FromHandle($proc.MainWindowHandle)

function All() { $win.FindAll($T::Descendants, [System.Windows.Automation.Condition]::TrueCondition) }

switch ($Action) {
  'text' {
    # every visible name, in order: what the screen says
    foreach ($e in All) {
      $n = $e.Current.Name
      if ($n -and -not $e.Current.IsOffscreen) { "{0,-10} {1}" -f $e.Current.ControlType.ProgrammaticName.Replace('ControlType.',''), $n }
    }
  }
  'invoke' {
    # the Nth enabled element whose name matches exactly
    $c = New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $Arg1)
    $hits = @($win.FindAll($T::Descendants, $c) | Where-Object { $_.Current.IsEnabled -and $_.GetSupportedPatterns() -contains [System.Windows.Automation.InvokePattern]::Pattern })
    if ($hits.Count -le $Index) { throw "No enabled '$Arg1' (found $($hits.Count))" }
    $hits[$Index].GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    "invoked '$Arg1' #$Index of $($hits.Count)"
  }
  'set' {
    # the Nth Edit whose name (usually its placeholder or label) matches
    $c = New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $Arg1)
    $hits = @($win.FindAll($T::Descendants, $c) | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Edit })
    if ($hits.Count -le $Index) { throw "No edit '$Arg1' (found $($hits.Count))" }
    $hits[$Index].GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Arg2)
    "set '$Arg1' #$Index"
  }
  'edits' {
    $c = New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Edit)
    $i = 0; foreach ($e in $win.FindAll($T::Descendants, $c)) { "{0} [{1}] value='{2}' offscreen={3}" -f $i++, $e.Current.Name, $e.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value, $e.Current.IsOffscreen }
  }
  'find' {
    # every element whose name contains the text, scrolled out of view or not
    foreach ($e in All) {
      $n = $e.Current.Name
      if ($n -and $n.IndexOf($Arg1, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
        "{0,-10} {1}{2}" -f $e.Current.ControlType.ProgrammaticName.Replace('ControlType.',''), $n, $(if ($e.Current.IsOffscreen) { '  (scrolled out of view)' } else { '' })
      }
    }
  }
  'dialog' {
    # content dialogs live in the same window in WinUI
    foreach ($e in All) { if ($e.Current.ControlType -eq [System.Windows.Automation.ControlType]::Text -and $e.Current.Name.Length -gt 40) { $e.Current.Name } }
  }
}
