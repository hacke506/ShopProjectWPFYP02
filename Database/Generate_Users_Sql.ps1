param(
    [Parameter(Mandatory = $true)]
    [string] $ExcelPath,
    [string] $OutputPath = (Join-Path $PSScriptRoot 'Fix_Users_3_Shops.sql'),
    [switch] $Force
)

$ErrorActionPreference = 'Stop'
if ((Test-Path -LiteralPath $OutputPath) -and -not $Force) {
    throw 'SQL-файл уже существует. Укажите -Force для перезаписи.'
}

function Quote-Sql([string] $Value) {
    return "N'" + $Value.Replace("'", "''") + "'"
}

function To-Hex([byte[]] $Bytes) {
    return [BitConverter]::ToString($Bytes).Replace('-', '')
}

$excel = $null
$book = $null
$sheet = $null
$range = $null
$users = @()
try {
    $source = (Resolve-Path -LiteralPath $ExcelPath).Path
    $excel = New-Object -ComObject Excel.Application
    $excel.Visible = $false
    $excel.DisplayAlerts = $false
    $book = $excel.Workbooks.Open($source, 0, $true)
    $sheet = $book.Worksheets.Item(1)
    $range = $sheet.UsedRange
    $cells = $range.Value2
    if ([string]$cells[1,3] -ne 'Логин' -or [string]$cells[1,4] -ne 'Пароль') {
        throw 'Ожидаются столбцы: Роль сотрудника, ФИО, Логин, Пароль.'
    }

    for ($i = 2; $i -le $cells.GetLength(0); $i++) {
        $login = ([string]$cells[$i,3]).Trim()
        if ([string]::IsNullOrWhiteSpace($login)) { continue }
        $role = ([string]$cells[$i,1]).Trim()
        if ($role -eq 'Авторизированный клиент' -or $role -eq 'Авторизованный клиент') {
            $role = 'Клиент'
        }
        $name = ([string]$cells[$i,2]).Trim() -split '\s+'
        $password = [string]$cells[$i,4]
        if ($role -notin @('Администратор', 'Менеджер', 'Клиент') -or
            $name.Count -ne 3 -or $login.Length -gt 50 -or $login -notmatch '@' -or
            [string]::IsNullOrEmpty($password)) {
            throw "Некорректная запись в строке $i. SQL не сформирован."
        }
        $users += [pscustomobject]@{
            Login = $login; LastName = $name[0]; FirstName = $name[1]
            MiddleName = $name[2]; Role = $role; Password = $password
        }
    }
}
finally {
    if ($book) { $book.Close($false) }
    if ($excel) { $excel.Quit() }
    foreach ($obj in @($range, $sheet, $book, $excel)) {
        if ($null -ne $obj) {
            [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($obj)
        }
    }
}

if ($users.Count -ne 10 -or
    @($users | Group-Object Login | Where-Object Count -ne 1).Count -ne 0 -or
    @($users | Where-Object Role -eq 'Администратор').Count -ne 3 -or
    @($users | Where-Object Role -eq 'Менеджер').Count -ne 3 -or
    @($users | Where-Object Role -eq 'Клиент').Count -ne 4) {
    throw 'Ожидаются 10 разных логинов: 3 администратора, 3 менеджера, 4 клиента.'
}

$sql = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Restore_Users.sql.template') -Encoding UTF8 -Raw
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try {
    foreach ($db in @('BicycleShopDB', 'ToyShop', 'BuildShopDB')) {
        $values = @()
        foreach ($u in $users) {
            $prefix = (@($u.Login, $u.LastName, $u.FirstName, $u.MiddleName, $u.Role) |
                ForEach-Object { Quote-Sql $_ }) -join ', '
            if ($db -eq 'BicycleShopDB') {
                $sha = [System.Security.Cryptography.SHA256]::Create()
                try {
                    $digest = To-Hex ($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($u.Password)))
                    $tail = Quote-Sql $digest
                }
                finally { $sha.Dispose() }
            }
            else {
                $salt = New-Object byte[] 16
                $rng.GetBytes($salt)
                $pbkdf = [System.Security.Cryptography.Rfc2898DeriveBytes]::new(
                    $u.Password, $salt, 600000,
                    [System.Security.Cryptography.HashAlgorithmName]::SHA256)
                try {
                    $tail = '0x' + (To-Hex ($pbkdf.GetBytes(32))) + ', 0x' + (To-Hex $salt)
                }
                finally { $pbkdf.Dispose() }
            }
            $values += "    ($prefix, $tail)"
        }
        $sql = $sql.Replace("__USER_ROWS_${db}__", ($values -join ",`r`n"))
    }
}
finally { $rng.Dispose() }

if ($sql -match '__USER_ROWS_') { throw 'Не удалось заполнить шаблон.' }
$destination = [System.IO.Path]::GetFullPath($OutputPath)
[System.IO.File]::WriteAllText($destination, $sql, [System.Text.UTF8Encoding]::new($true))
Write-Host "Готово: $destination. Откройте в SSMS и выполните."
Write-Host 'Не добавляйте сформированный файл в Git: он содержит данные учетных записей.'
