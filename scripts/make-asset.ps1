Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap(256, 256)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.Clear([System.Drawing.Color]::Transparent)
# body
$brush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 90, 110, 120))
$g.FillEllipse($brush, 40, 90, 180, 130)
# head
$g.FillEllipse($brush, 120, 30, 100, 90)
# ears
$g.FillPolygon($brush, @(New-Object System.Drawing.Point(130,50), New-Object System.Drawing.Point(150,10), New-Object System.Drawing.Point(170,45)))
$g.FillPolygon($brush, @(New-Object System.Drawing.Point(180,45), New-Object System.Drawing.Point(200,10), New-Object System.Drawing.Point(220,50)))
# eyes
$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$g.FillEllipse($white, 145, 60, 18, 18)
$g.FillEllipse($white, 185, 60, 18, 18)
$black = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::Black)
$g.FillEllipse($black, 150, 65, 8, 8)
$g.FillEllipse($black, 190, 65, 8, 8)
# nose
$g.FillEllipse($black, 165, 90, 14, 10)
$g.Dispose()
$bmp.Save('C:\WolfTrails\src\WolfTrails.App\Assets\wolf.png', [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host 'wolf.png created'
