param($S)
$w=New-Object -ComObject Word.Application; $w.Visible=$false
try { foreach($v in '9.5','10.5'){ $d=$w.Documents.Open("$S\c$v\docs\book\GHCAA-Documentation-Book.docx",$false,$true); Write-Output "$v pages $($d.ComputeStatistics(2))"; $d.SaveAs([ref]"$S\word$v.pdf",[ref]17); $d.Close($false) } } finally { $w.Quit() }
