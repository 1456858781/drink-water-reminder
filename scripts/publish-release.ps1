# 发布脚本：创建/更新 GitHub Release 并上传资产（中文文件名通过 name 查询参数指定）
# 依赖环境变量：GH_TOKEN、GITHUB_REPOSITORY（GitHub Actions 会自动提供）
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$script:reported = $false

function Fail([string]$msg) {
    $one = ($msg -replace "`r?`n", ' | ')
    Write-Host "::error title=Publish Release::$one"
    $script:reported = $true
    throw $one
}

try {
    $token = $env:GH_TOKEN
    if (-not $token) { Fail '缺少 GH_TOKEN 环境变量' }
    $repo = $env:GITHUB_REPOSITORY
    if (-not $repo) { Fail '缺少 GITHUB_REPOSITORY 环境变量' }

    $root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
    $tag = 'v1.0.0'
    $title = '喝水智能提醒 v1.0.0'
    $files = @('喝水智能提醒.exe', '使用说明.md')

    foreach ($f in $files) {
        $p = Join-Path $root $f
        if (-not (Test-Path -LiteralPath $p)) { Fail "缺少发布文件：$f" }
    }

    $notes = @'
## 喝水智能提醒 v1.0.0

一个常驻 Windows 托盘、按工作时段定时提醒你按时按量喝水的桌面小工具。

### 主要功能
- 工作日按设定间隔定时弹出提醒卡片（喝了 / 稍后 10 分钟 / 跳过本次）
- 今日饮水进度、每日目标、完成度与近 7 天柱状图
- 支持午休时段免打扰、仅工作日提醒、提示音与开机自启
- 设置与记录仅保存在本机，不联网、不上传

### 下载
- `喝水智能提醒.exe`：Windows 单文件绿色版，下载后双击即可运行，无需安装
- `使用说明.md`：安装与使用说明

### 运行环境
Windows 7 SP1 及以上（依赖系统自带的 .NET Framework 4.x）
'@

    $headers = @{
        Authorization          = "Bearer $token"
        Accept                 = 'application/vnd.github+json'
        'X-GitHub-Api-Version' = '2022-11-28'
        'User-Agent'           = 'drink-water-reminder-release-script'
    }
    $api = "https://api.github.com/repos/$repo"

    # 1) 创建或更新 Release
    $payload = @{
        tag_name         = $tag
        target_commitish = $env:GITHUB_SHA
        name             = $title
        body             = $notes
        draft            = $false
        prerelease       = $false
    } | ConvertTo-Json -Depth 4
    $payloadBytes = [System.Text.Encoding]::UTF8.GetBytes($payload)

    $r = Invoke-WebRequest -Method Get -Uri "$api/releases/tags/$tag" -Headers $headers -SkipHttpErrorCheck
    if ($r.StatusCode -eq 200) {
        $rel = $r.Content | ConvertFrom-Json
        $r = Invoke-WebRequest -Method Patch -Uri "$api/releases/$($rel.id)" -Headers $headers -ContentType 'application/json; charset=utf-8' -Body $payloadBytes -SkipHttpErrorCheck
        if ($r.StatusCode -ne 200) { Fail "更新 Release 失败：HTTP $($r.StatusCode) $($r.Content)" }
        Write-Host "已更新 Release：$tag"
    }
    elseif ($r.StatusCode -eq 404) {
        $r = Invoke-WebRequest -Method Post -Uri "$api/releases" -Headers $headers -ContentType 'application/json; charset=utf-8' -Body $payloadBytes -SkipHttpErrorCheck
        if ($r.StatusCode -ne 201) { Fail "创建 Release 失败：HTTP $($r.StatusCode) $($r.Content)" }
        Write-Host "已创建 Release：$tag"
    }
    else {
        Fail "查询 Release 失败：HTTP $($r.StatusCode) $($r.Content)"
    }
    $rel = $r.Content | ConvertFrom-Json
    $rid = $rel.id
    Write-Host "Release id=$rid  $($rel.html_url)"

    # 2) 删除旧资产
    foreach ($a in @($rel.assets)) {
        if ($null -ne $a -and $a.id) {
            $d = Invoke-WebRequest -Method Delete -Uri "$api/releases/assets/$($a.id)" -Headers $headers -SkipHttpErrorCheck
            if ($d.StatusCode -ne 204 -and $d.StatusCode -ne 404) { Fail "删除旧资产失败：$($a.name) HTTP $($d.StatusCode) $($d.Content)" }
            Write-Host "已移除旧资产：$($a.name)"
        }
    }

    # 3) 上传新资产（用 name 查询参数指定中文文件名）
    foreach ($f in $files) {
        $enc = [System.Uri]::EscapeDataString($f)
        $up = "https://uploads.github.com/repos/$repo/releases/$rid/assets?name=$enc"
        $full = Join-Path $root $f
        $u = Invoke-WebRequest -Method Post -Uri $up -Headers $headers -ContentType 'application/octet-stream' -InFile $full -SkipHttpErrorCheck
        if ($u.StatusCode -ne 201) { Fail "上传 $f 失败：HTTP $($u.StatusCode) $($u.Content)" }
        $asset = $u.Content | ConvertFrom-Json
        if ($asset.name -ne $f) { Fail "资产名称异常：期望 [$f]，实际 [$($asset.name)]" }
        Write-Host "已上传：$($asset.name)（$($asset.size) 字节）"
    }

    # 4) 复核
    $check = Invoke-WebRequest -Method Get -Uri "$api/releases/tags/$tag" -Headers $headers -SkipHttpErrorCheck
    $final = $check.Content | ConvertFrom-Json
    foreach ($a in @($final.assets)) {
        if ($null -ne $a) { Write-Host "资产确认：$($a.name)  $($a.size) 字节  $($a.browser_download_url)" }
    }
}
catch {
    if (-not $script:reported) {
        Write-Host "::error title=Publish Release::$($_.Exception.Message -replace "`r?`n", ' | ')"
    }
    throw
}
