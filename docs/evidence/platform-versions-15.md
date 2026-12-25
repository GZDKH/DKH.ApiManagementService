# DKH.ApiManagementService dependency update for issue 15

- Platform 64013, !223 at `ccdf1dbf1d0e0ab0ec92ecabb09d431e58ceec22`
- Platform 64387, !224 at `0ea80b98441353baa557a41987f4a90353f8325b`

The second update retains the first and raises Authentication.Keycloak
from 1.9.1 to 1.9.2. The package file matches the second bot commit byte for byte.

The staged dependency check verified 39/39 internal packages, compiled the
consumer and compared 5 assemblies against the baseline.

Job 263298 rejected the Common compiler package publication. Preserve the
negative architecture checks. The test compiler must use an independently
reviewed A71 bundle from the accepted CommerceNetworkService source.
Package validation alone cannot qualify this update for merge.

## Compiler input

The pinned v2 manifest comes from [AgentRules !1841](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/merge_requests/1841)
at `749c40fe374a90410c89f19496f12fa7f1d25125`. Its SHA-256 is `83fa421634763b6b773cce3731bbd43422c5c7f6627ac2c83f9900255867a2ba`.
The three test-only sources are exact copies of the protected
[Commerce !377](https://gitlab.xnata.com/gzdkh/services/DKH.CommerceNetworkService/-/merge_requests/377)
revision `7feb11a3a5d0ce8c5bb54026b0dacb1bfe7c236d`. The receiver verifies the manifest and member digests.
