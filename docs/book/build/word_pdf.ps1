# Fills the contents and page-number fields of the Word book, saves it and its PDF, and prints the
# page each chapter starts on. Needs Word.
#   powershell -File docs\book\build\word_pdf.ps1 <book.docx> <book.pdf>
param([string]$Docx, [string]$Pdf)
$Docx = (Resolve-Path $Docx).Path
$Pdf = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Pdf)
$word = New-Object -ComObject Word.Application
$word.Visible = $false
$word.DisplayAlerts = 0
try {
    $doc = $word.Documents.Open($Docx, $false, $false)
    $doc.Repaginate()
    foreach ($contents in $doc.TablesOfContents) { $contents.Update() }
    [void]$doc.Fields.Update()
    $doc.Repaginate()
    foreach ($contents in $doc.TablesOfContents) { $contents.UpdatePageNumbers() }
    $starts = @{}
    $order = @()
    foreach ($p in $doc.Paragraphs) {
        if ($p.OutlineLevel -eq 1) {
            $text = $p.Range.Text.Trim()
            if ($text -match '^(Chapter \d+|References|Appendix A)') {
                $order += $matches[1]
                $starts[$matches[1]] = $p.Range.Information(3)
            }
        }
    }
    $doc.Save()
    # 17 is PDF; the last arguments keep headings as PDF bookmarks.
    $doc.ExportAsFixedFormat($Pdf, 17, $false, 0, 0, 1, 1, 0, $true, $true, 1)
    $line = ($order | ForEach-Object { "$_ $($starts[$_])" }) -join ', '
    Write-Output "total $($doc.ComputeStatistics(2)) pages: $line"
    if ($starts['Appendix A']) {
        Write-Output "Chapter 1 to the References: $($starts['Appendix A'] - $starts['Chapter 1']) pages"
    }
    $doc.Close($false)
} finally { $word.Quit() }
