# Writes JUnit XML for the installer test, so CI reports it with the other test results. Dot-source this file,
# collect cases with Add-JUnitCase, and write them with Save-JUnit.

# A new suite: a name and an empty list of cases.
function New-JUnitSuite([string]$Name) {
    [pscustomobject]@{ Name = $Name; Cases = [Collections.Generic.List[object]]::new(); Started = [DateTime]::UtcNow }
}

# Adds one case. Outcome is passed or failed; Message explains a failure. There is no skipped outcome: a check that
# cannot run fails with the reason.
function Add-JUnitCase($Suite, [string]$Name, [ValidateSet('passed', 'failed')][string]$Outcome = 'passed',
                       [string]$Message = '', [double]$Seconds = 0) {
    $Suite.Cases.Add([pscustomobject]@{ Name = $Name; Outcome = $Outcome; Message = $Message; Seconds = $Seconds })
}

# Writes the suite to Path (creating its folder). Does nothing when Path is empty.
function Save-JUnit($Suite, [string]$Path) {
    if (-not $Path) { return }
    $dir = Split-Path -Parent $Path
    if ($dir) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    $failures = @($Suite.Cases | Where-Object Outcome -eq 'failed').Count
    $total = ([DateTime]::UtcNow - $Suite.Started).TotalSeconds
    $settings = [Xml.XmlWriterSettings]@{ Indent = $true; Encoding = [Text.UTF8Encoding]::new($false) }
    $w = [Xml.XmlWriter]::Create($Path, $settings)
    try {
        $w.WriteStartElement('testsuites')
        $w.WriteStartElement('testsuite')
        $w.WriteAttributeString('name', $Suite.Name)
        $w.WriteAttributeString('tests', [string]$Suite.Cases.Count)
        $w.WriteAttributeString('failures', [string]$failures)
        $w.WriteAttributeString('errors', '0')
        $w.WriteAttributeString('skipped', '0')
        $w.WriteAttributeString('time', $total.ToString('0.###', [Globalization.CultureInfo]::InvariantCulture))
        foreach ($c in $Suite.Cases) {
            $w.WriteStartElement('testcase')
            $w.WriteAttributeString('classname', $Suite.Name)
            $w.WriteAttributeString('name', $c.Name)
            $w.WriteAttributeString('time', ([double]$c.Seconds).ToString('0.###', [Globalization.CultureInfo]::InvariantCulture))
            if ($c.Outcome -eq 'failed') {
                $w.WriteStartElement('failure')
                $w.WriteAttributeString('message', $c.Message)
                $w.WriteString($c.Message)
                $w.WriteEndElement()
            }
            $w.WriteEndElement()
        }
        $w.WriteEndElement()
        $w.WriteEndElement()
    } finally { $w.Dispose() }
}
