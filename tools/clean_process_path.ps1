<#
Removes duplicate PATH/Path entries from the current PowerShell process.

Use this before Start-Process commands that use output redirection. Some
launchers can provide both PATH and Path in the process environment, which
causes .NET process-start APIs to fail with:

Item has already been added. Key in dictionary: 'Path' Key being added: 'PATH'

Dot-source the script so the cleanup applies to the current shell:

. .\tools\clean_process_path.ps1
#>

$pathValue = [Environment]::GetEnvironmentVariable('PATH', 'Process')
if ([string]::IsNullOrEmpty($pathValue)) {
    $pathValue = [Environment]::GetEnvironmentVariable('Path', 'Process')
}

[Environment]::SetEnvironmentVariable('PATH', $null, 'Process')
[Environment]::SetEnvironmentVariable('Path', $pathValue, 'Process')
