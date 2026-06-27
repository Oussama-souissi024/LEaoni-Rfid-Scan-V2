# Script de configuration du .env Supabase Local
# A exécuter après le git clone, depuis C:\Users\oussa\supabase-local\docker\

# IMPORTANT: Generate fresh secrets before running this script.
# Use generate-jwt-keys.ps1 to create JWT_SECRET, ANON_KEY, and SERVICE_ROLE_KEY.
$JWT_SECRET       = $env:SUPABASE_JWT_SECRET
$ANON_KEY         = $env:SUPABASE_ANON_KEY
$SERVICE_ROLE_KEY = $env:SUPABASE_SERVICE_ROLE_KEY
$POSTGRES_PASS    = $env:SUPABASE_POSTGRES_PASSWORD
$LOCAL_IP         = $env:SUPABASE_LOCAL_IP

if ([string]::IsNullOrWhiteSpace($JWT_SECRET) -or [string]::IsNullOrWhiteSpace($POSTGRES_PASS)) {
    Write-Error "Required environment variables not set. Export SUPABASE_JWT_SECRET, SUPABASE_ANON_KEY, SUPABASE_SERVICE_ROLE_KEY, SUPABASE_POSTGRES_PASSWORD, and SUPABASE_LOCAL_IP before running."
    exit 1
}

$envPath = "C:\Users\oussa\supabase-local\docker\.env"

if (-not (Test-Path $envPath)) {
    Write-Error "❌ .env.example introuvable. Vérifier que le clone est terminé."
    exit 1
}

Write-Host "📝 Configuration du .env Supabase Local..."

# Lire le contenu
$content = Get-Content $envPath -Raw

# Remplacer les valeurs clés
$content = $content -replace 'POSTGRES_PASSWORD=.*',         "POSTGRES_PASSWORD=$POSTGRES_PASS"
$content = $content -replace 'JWT_SECRET=.*',                "JWT_SECRET=$JWT_SECRET"
$content = $content -replace 'ANON_KEY=.*',                  "ANON_KEY=$ANON_KEY"
$content = $content -replace 'SERVICE_ROLE_KEY=.*',          "SERVICE_ROLE_KEY=$SERVICE_ROLE_KEY"
$content = $content -replace 'SITE_URL=.*',                  "SITE_URL=http://${LOCAL_IP}:8000"
$content = $content -replace 'API_EXTERNAL_URL=.*',          "API_EXTERNAL_URL=http://${LOCAL_IP}:8000"
$content = $content -replace 'SUPABASE_PUBLIC_URL=.*',       "SUPABASE_PUBLIC_URL=http://${LOCAL_IP}:8000"
$DASHBOARD_PASS = $env:SUPABASE_DASHBOARD_PASSWORD
if ([string]::IsNullOrWhiteSpace($DASHBOARD_PASS)) { $DASHBOARD_PASS = [System.Guid]::NewGuid().ToString('N').Substring(0,16) + 'A1!' }
$content = $content -replace 'DASHBOARD_PASSWORD=.*',        "DASHBOARD_PASSWORD=$DASHBOARD_PASS"

$content | Set-Content $envPath -Encoding UTF8 -NoNewline

Write-Host "✅ .env configuré avec succès !"
Write-Host "   - POSTGRES_PASSWORD: [REDACTED]"
Write-Host "   - JWT_SECRET: $($JWT_SECRET.Substring(0,8))..."
Write-Host "   - SITE_URL: http://${LOCAL_IP}:8000"
Write-Host "   - DASHBOARD_PASSWORD: [REDACTED]"
