# DKH.ApiManagementService

<!-- BEGIN REQUIRED-READING -->

Before GZDKH work, read `agents/DKH.AgentRules/AGENTS.md` and
`agents/DKH.AgentRules/rules/codex/triggers.md`. Use the GZDKH workspace
supplied for the task if it contains both files. Otherwise search the ancestors
of `git rev-parse --path-format=absolute --git-common-dir` for both files.
If neither location contains both files, ask for the GZDKH workspace path.
Open further rules only when triggered.

<!-- END REQUIRED-READING -->

Owns API keys, permission checks, usage and trusted-workflow scope tokens.
Store only the key hash; return a newly generated raw key once and never expose
an existing secret. Preserve API-key scope boundaries when changing validation
or temporary token issuance.

For setup or current verification commands, read `README.md` and the actual
project manifests/CI.
