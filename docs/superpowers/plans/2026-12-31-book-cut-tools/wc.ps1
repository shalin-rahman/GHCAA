param($S,[string[]]$N)
$w=New-Object -ComObject Word.Application; $w.Visible=$false; $w.DisplayAlerts=0
try { foreach($v in $N.Split(',')){ $d=$w.Documents.Open("$S\$v.docx",$false,$true); $d.Repaginate(); $t=$d.ComputeStatistics(2); $o="$v total $t :"
 foreach($p in $d.Paragraphs){ if($p.OutlineLevel -eq 1){ $x=$p.Range.Text.Trim(); if($x -match '^(Chapter \d+|References)'){ $o+=" [$($matches[1]) $($p.Range.Information(3))]" } } }
 Write-Output $o; $d.SaveAs([ref]"$S\$v.pdf",[ref]17); $d.Close($false) } } finally { $w.Quit() }
