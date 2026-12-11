$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$pluginRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$agy = Get-Command agy -ErrorAction SilentlyContinue
if (-not $agy) {
    throw 'agy CLI was not found. Install Antigravity CLI before building a release.'
}

& $agy.Source plugin validate $pluginRoot --strict
if ($LASTEXITCODE -ne 0) {
    throw "Plugin validation failed with exit code $LASTEXITCODE"
}

$version = '2.1.0'
$releaseName = "gemini-chan-plugin-v$version"
$outputDir = Join-Path $pluginRoot 'dist-release'
$zipPath = Join-Path $outputDir "$releaseName.zip"
$stage = Join-Path ([System.IO.Path]::GetTempPath()) "gemini-chan-release-$([guid]::NewGuid().ToString('N'))"
$files = @(
    'plugin.json',
    'mcp_config.json',
    'hooks.json',
    'server.py',
    'quota_provider.py',
    'hook_handler.py',
    'README.md',
    'LICENSE'
)
$directories = @('assets', 'bin', 'overlay', 'skills')

foreach ($file in $files) {
    if (-not (Test-Path (Join-Path $pluginRoot $file) -PathType Leaf)) {
        throw "Required release file is missing: $file"
    }
}
foreach ($directory in $directories) {
    if (-not (Test-Path (Join-Path $pluginRoot $directory) -PathType Container)) {
        throw "Required release directory is missing: $directory"
    }
}
if (-not (Test-Path (Join-Path $pluginRoot 'ui\dist') -PathType Container)) {
    throw 'Required release directory is missing: ui/dist (run npm run build in ui/).'
}

try {
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $stage 'ui') -Force | Out-Null

    foreach ($file in $files) {
        Copy-Item (Join-Path $pluginRoot $file) -Destination (Join-Path $stage $file)
    }
    foreach ($directory in $directories) {
        Copy-Item (Join-Path $pluginRoot $directory) -Destination (Join-Path $stage $directory) -Recurse
    }
    Copy-Item (Join-Path $pluginRoot 'ui\dist') -Destination (Join-Path $stage 'ui\dist') -Recurse

    # Marketplace downloads are limited to 64 MiB. Drop duplicate static poses_png
    # (runtime uses poses_notail + dynamic pose_tail.png) and lightly scale packaged
    # animation sheets to HD supersampling while keeping source artwork untouched.
    $dupPoses = Join-Path $stage 'assets\poses_png'
    if (Test-Path $dupPoses) { Remove-Item -LiteralPath $dupPoses -Recurse -Force }

    $animationDir = Join-Path $stage 'assets\animations'
    $manifestPath = Join-Path $animationDir 'manifest.json'
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    $manifest = [System.IO.File]::ReadAllText($manifestPath, $utf8NoBom) | ConvertFrom-Json
    foreach ($action in $manifest.actions.PSObject.Properties) {
        $spec = $action.Value
        $scale = if ($action.Name -eq 'walk') { 0.62 } else { 0.56 }
        $frameWidth = [int][Math]::Floor([double]$spec.frame_w * $scale)
        $frameHeight = [int][Math]::Floor([double]$spec.frame_h * $scale)
        $targetWidth = $frameWidth * [int]$spec.cols
        $targetHeight = $frameHeight * [int]$spec.rows
        $sheetPath = Join-Path $animationDir $spec.sheet
        $resizedPath = "$sheetPath.resized.png"
        $sourceImage = [System.Drawing.Bitmap]::FromFile($sheetPath)
        try {
            $scaledImage = New-Object System.Drawing.Bitmap(
                $targetWidth,
                $targetHeight,
                [System.Drawing.Imaging.PixelFormat]::Format32bppArgb
            )
            try {
                $graphics = [System.Drawing.Graphics]::FromImage($scaledImage)
                try {
                    $graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
                    $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
                    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                    $graphics.Clear([System.Drawing.Color]::Transparent)
                    $graphics.DrawImage($sourceImage, 0, 0, $targetWidth, $targetHeight)
                }
                finally {
                    $graphics.Dispose()
                }
                $scaledImage.Save($resizedPath, [System.Drawing.Imaging.ImageFormat]::Png)
            }
            finally {
                $scaledImage.Dispose()
            }
        }
        finally {
            $sourceImage.Dispose()
        }
        Move-Item -LiteralPath $resizedPath -Destination $sheetPath -Force
        $spec.frame_w = $frameWidth
        $spec.frame_h = $frameHeight
    }
    [System.IO.File]::WriteAllText(
        $manifestPath,
        (($manifest | ConvertTo-Json -Depth 20) + [Environment]::NewLine),
        (New-Object System.Text.UTF8Encoding($false))
    )

    $excludedDirectories = @('.git', 'node_modules', '__pycache__', 'dist-release')
    Get-ChildItem -LiteralPath $stage -Directory -Recurse -Force |
        Where-Object { $_.Name -in $excludedDirectories } |
        Sort-Object { $_.FullName.Length } -Descending |
        ForEach-Object { Remove-Item -LiteralPath $_.FullName -Recurse -Force }
    Get-ChildItem -LiteralPath $stage -File -Recurse -Force |
        Where-Object { $_.Extension -in @('.pyc', '.tmp') } |
        ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }

    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
    if (Test-Path $zipPath) {
        Remove-Item -LiteralPath $zipPath -Force
    }
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zipPath -CompressionLevel Optimal

    $archive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        $forbidden = $archive.Entries |
            Where-Object { $_.FullName -match '(^|/)(\.git|node_modules|__pycache__|dist-release)(/|$)|\.pyc$|\.tmp$' }
        if ($forbidden) {
            throw "Release archive contains excluded paths: $($forbidden.FullName -join ', ')"
        }
    }
    finally {
        $archive.Dispose()
    }

    & $agy.Source plugin validate $zipPath --strict
    if ($LASTEXITCODE -ne 0) {
        throw "Release zip validation failed with exit code $LASTEXITCODE"
    }

    $sha256 = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
    $marketplacePath = Join-Path $pluginRoot 'marketplace.json'
    $marketplace = [System.IO.File]::ReadAllText($marketplacePath, $utf8NoBom) | ConvertFrom-Json
    $pluginEntry = $marketplace.plugins | Where-Object { $_.name -eq 'gemini-chan' } | Select-Object -First 1
    if (-not $pluginEntry) {
        throw 'marketplace.json does not contain a gemini-chan plugin entry.'
    }
    $pluginEntry.source.sha256 = $sha256
    [System.IO.File]::WriteAllText(
        $marketplacePath,
        (($marketplace | ConvertTo-Json -Depth 20) + [Environment]::NewLine),
        $utf8NoBom
    )

    Write-Output "Release package: $zipPath"
    Write-Output "SHA256: $sha256"
}
finally {
    if (Test-Path $stage) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
