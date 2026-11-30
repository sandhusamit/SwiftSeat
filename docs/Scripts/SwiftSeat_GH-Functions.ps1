#1 =========================================================================== github functions ====================================================================



#1.1 ======================================== Connect to GitHub project ================================ #
function Connect-GHProject {
    param (
        [Parameter(Mandatory = $true)]
        [string]$ProjectName,

        [string]$Organization = $null,

        [switch]$ForceLogin
    )

    # Verify GitHub CLI installation
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
        throw "GitHub CLI is not installed."
    }

    # Check authentication
    gh auth status --hostname github.com 2>$null | Out-Null

    if ($LASTEXITCODE -ne 0 -or $ForceLogin) {

        Write-Host "Authenticating with GitHub..." -ForegroundColor Cyan

        gh auth login `
            --hostname github.com `
            --git-protocol https `
            --web `
            --scopes project

        if ($LASTEXITCODE -ne 0) {
            throw "GitHub authentication failed."
        }
    }

    # Retrieve authenticated username
    $Username = gh api user --jq ".login"

    if ($LASTEXITCODE -ne 0) {
        throw "Could not retrieve authenticated user."
    }

    # Determine project owner
    if ([string]::IsNullOrWhiteSpace($Organization)) {
        $Owner = $Username
    }
    else {
        $Owner = $Organization
    }

    # Retrieve projects
    $Result = gh project list `
        --owner $Owner `
        --limit 1000 `
        --format json

    if ($LASTEXITCODE -ne 0) {
        throw "Unable to retrieve projects. Check permissions."
    }

    $Projects = $Result | ConvertFrom-Json

    # Find project by name
    $Matches = @($Projects.projects | Where-Object {
        $_.title -eq $ProjectName
    })

    if ($Matches.Count -eq 0) {
        throw "Project '$ProjectName' not found under '$Owner'."
    }

    if ($Matches.Count -gt 1) {
        throw "Multiple projects found with the same name."
    }

    $Project = $Matches[0]

    # Store active project context
    $global:GHContext = [PSCustomObject]@{
        Username      = $Username
        Owner         = $Owner
        Organization  = $Organization
        ProjectName   = $Project.title
        ProjectNumber = $Project.number
        ProjectId     = $Project.id
        ProjectUrl    = $Project.url
    }

    Write-Host "`nConnected successfully!" -ForegroundColor Green

    $global:GHContext
}

#1.2 ======================================== Move User Story from X to Y in current project ================================ #
function Move-UserStory {
    param (
        [Parameter(Mandatory = $true)]
        [int]$IssueNumber,

        [Parameter(Mandatory = $true)]
        [string]$TargetColumn,

        [string]$Repository
    )

    # Verify active project context
    if (-not $global:GHContext) {
        throw "Run Connect-GHProject first."
    }

    $Owner = $GHContext.Owner
    $ProjectNumber = $GHContext.ProjectNumber
    $ProjectId = $GHContext.ProjectId

    # Infer repository from current directory if not provided
    if (-not $Repository) {
        $Repository = gh repo view --json nameWithOwner `
            --jq ".nameWithOwner"

        if ($LASTEXITCODE -ne 0) {
            throw "Specify a repository or run from a Git repository."
        }
    }

    # Retrieve project fields
    $Fields = gh project field-list $ProjectNumber `
        --owner $Owner --limit 100 --format json |
        ConvertFrom-Json

    if ($LASTEXITCODE -ne 0) {
        throw "Could not retrieve project fields."
    }

    $StatusField = $Fields.fields |
        Where-Object { $_.name -eq "Status" }

    $TargetOption = $StatusField.options |
        Where-Object { $_.name -eq $TargetColumn }

    if (-not $TargetOption) {
        throw "Column '$TargetColumn' does not exist."
    }

    # Retrieve parent issue
    $ParentIssue = gh api "repos/$Repository/issues/$IssueNumber" |
        ConvertFrom-Json

    if ($LASTEXITCODE -ne 0 -or -not $ParentIssue) {
        throw "Issue #$IssueNumber could not be retrieved."
    }

    # Retrieve all descendants recursively
    function Get-SubIssues {
        param (
            [string]$Repo,
            [int]$Number
        )

        $Response = gh api `
            "repos/$Repo/issues/$Number/sub_issues" `
            --paginate --slurp

        if ($LASTEXITCODE -ne 0) {
            throw "Failed to retrieve sub-issues of #$Number."
        }

        $Pages = $Response | ConvertFrom-Json

        foreach ($Page in $Pages) {
            foreach ($Child in $Page) {

                $ChildRepo = $Child.repository_url `
                    -replace "^https://api.github.com/repos/", ""

                $Child

                Get-SubIssues `
                    -Repo $ChildRepo `
                    -Number $Child.number
            }
        }
    }

    $Issues = @($ParentIssue)
    $Issues += @(Get-SubIssues `
        -Repo $Repository `
        -Number $IssueNumber)

    # Retrieve project items
    $ProjectItems = gh project item-list $ProjectNumber `
        --owner $Owner --limit 1000 --format json |
        ConvertFrom-Json

    if ($LASTEXITCODE -ne 0) {
        throw "Could not retrieve project items."
    }

    Write-Host "`nMoving issue #$IssueNumber and its descendants..." `
        -ForegroundColor Cyan

    $Moved = 0

    foreach ($Issue in $Issues) {

        # Match using issue URL, not title
        $Item = $ProjectItems.items |
            Where-Object {
                $_.content.url -eq $Issue.html_url
            }

        if (-not $Item) {
            Write-Warning "Issue #$($Issue.number) is not on the board."
            continue
        }

        gh project item-edit `
            --id $Item.id `
            --project-id $ProjectId `
            --field-id $StatusField.id `
            --single-select-option-id $TargetOption.id

        if ($LASTEXITCODE -eq 0) {
            Write-Host "[OK] #$($Issue.number) $($Issue.title)" `
                -ForegroundColor Green

            $Moved++
        }
        else {
            Write-Warning "Failed to move #$($Issue.number)."
        }
    }

    Write-Host "`nMoved $Moved/$($Issues.Count) issues to $TargetColumn." `
        -ForegroundColor Cyan
}




