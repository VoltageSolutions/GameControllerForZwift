# Turns LICENSE.md into RTF for the installer's license page (INST-024). Inno Setup shows a .txt or .rtf file there,
# not Markdown, so without this the page shows the raw Markdown marks.
#
# It handles the Markdown that LICENSE.md uses: # to ### headings, paragraphs wrapped over several lines, a line
# break made with two trailing spaces, * bullets, **bold**, _italic_, and [text](link). Anything else stays as text.

function ConvertTo-LicenseRtf {
    param(
        [Parameter(Mandatory)][string]$Markdown
    )

    # Escapes RTF's special characters, and writes characters outside ASCII as \u escapes.
    function Escape([string]$text) {
        $sb = [System.Text.StringBuilder]::new()
        foreach ($c in $text.ToCharArray()) {
            switch ($c) {
                '\' { [void]$sb.Append('\\') }
                '{' { [void]$sb.Append('\{') }
                '}' { [void]$sb.Append('\}') }
                default {
                    if ([int]$c -gt 127) { [void]$sb.Append("\u$([int][char]$c)?") }
                    else { [void]$sb.Append($c) }
                }
            }
        }
        $sb.ToString()
    }

    # Bold, italic, and links, after escaping, so the marks never reach the page.
    function Inline([string]$text) {
        $t = Escape $text
        $t = [regex]::Replace($t, '\[([^\]]+)\]\(([^)]+)\)', {
            param($m) '{\field{\*\fldinst HYPERLINK "' + $m.Groups[2].Value + '"}{\fldrslt ' + $m.Groups[1].Value + '}}'
        })
        $t = [regex]::Replace($t, '\*\*(.+?)\*\*', '{\b $1}')
        $t = [regex]::Replace($t, '(?<![\w\\])_(.+?)_(?!\w)', '{\i $1}')
        $t
    }

    $out = [System.Text.StringBuilder]::new()
    [void]$out.Append('{\rtf1\ansi\ansicpg1252\deff0{\fonttbl{\f0\fswiss Segoe UI;}}\viewkind4\uc1\f0\fs18' + "`r`n")

    $block = [System.Collections.Generic.List[string]]::new()
    $kind = 'none'

    # Writes the paragraph or bullet gathered so far as one RTF paragraph.
    $flush = {
        if ($block.Count -eq 0) { return }
        $parts = for ($i = 0; $i -lt $block.Count; $i++) {
            $line = $block[$i]
            $hard = $line.EndsWith('  ')
            $text = Inline ($line.Trim())
            if ($hard -and $i -lt $block.Count - 1) { "$text\line " } else { "$text " }
        }
        $body = (-join $parts).TrimEnd()
        if ($kind -eq 'bullet') {
            [void]$out.Append("\pard\li360\fi-240\sa80 \bullet\tab $body\par`r`n")
        }
        else {
            [void]$out.Append("\pard\sa120 $body\par`r`n")
        }
        $block.Clear()
    }

    foreach ($raw in ($Markdown -split "`r?`n")) {
        if ($raw -match '^(#{1,3})\s+(.*)$') {
            & $flush
            $size = @{ 1 = 28; 2 = 24; 3 = 20 }[$Matches[1].Length]
            [void]$out.Append("\pard\sb160\sa80\b\fs$size $(Inline $Matches[2].Trim())\b0\fs18\par`r`n")
            $kind = 'none'
            continue
        }
        if ($raw.Trim() -eq '') {
            & $flush
            $kind = 'none'
            continue
        }
        if ($raw -match '^\*\s+(.*)$') {
            & $flush
            $kind = 'bullet'
            $block.Add($Matches[1])
            continue
        }
        if ($kind -eq 'none') { $kind = 'paragraph' }
        $block.Add($raw)
    }
    & $flush

    [void]$out.Append('}')
    $out.ToString()
}
