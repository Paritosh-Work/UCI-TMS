# ================= CONFIGURATION =================
$AppName = "tmsuciqa"
$DeployUrl = "tmsuciqa.scm.azurewebsites.net:443/tmsuciqa.git"  # ❗️removed https:// here
$DeployUser = "`$tmsuciqa"   # keep `$` escaped with backtick
$DeployPass = "DnnyMajLaxYx3mEnlPrf1iW4h09BqguAdzLtGSr38CwjLElsMbfC6tJLhglM"
$BuildDir = "build"
$Branch = "master"
# =================================================

Write-Host "Starting deployment to Azure App Service: $AppName" -ForegroundColor Cyan

# Step 1️ — Install dependencies
Write-Host " Installing dependencies..." -ForegroundColor Yellow
npm install --force

# Step 2️ — Build React app (fixing CI variable for Windows)
Write-Host " Building React app..." -ForegroundColor Yellow
$env:CI = "false"
npm run build

if (-not (Test-Path $BuildDir)) {
    Write-Host "Build failed! Build directory not found." -ForegroundColor Red
    exit 1
}

# Step 2.5️ — Copy web.config to build directory for Azure URL rewriting
Write-Host " Copying web.config to build directory..." -ForegroundColor Yellow
Copy-Item -Path "web.config" -Destination "$BuildDir\web.config" -Force

# Step 3️ — Prepare and deploy
Write-Host " Preparing deployment package..." -ForegroundColor Yellow
Set-Location $BuildDir
git init
git config user.email "deploy@$AppName.local"
git config user.name "Azure Deploy Bot"

git add .
git commit -m "Deploy $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"

# Step 4️ — Push build to Azure Kudu Git
Write-Host " Deploying to Azure App Service..." -ForegroundColor Cyan
$EncodedPass = [uri]::EscapeDataString($DeployPass)
$AuthUrl = "https://${DeployUser}:${EncodedPass}@${DeployUrl}"
git push --force "$AuthUrl" master:$Branch

if ($LASTEXITCODE -ne 0) {
    Write-Host " Deployment failed!" -ForegroundColor Red
    Set-Location ..
    exit 1
}

Set-Location ..
Write-Host " Deployment successful!" -ForegroundColor Green
Write-Host " Visit your app at: https://${AppName}.azurewebsites.net" -ForegroundColor Green
