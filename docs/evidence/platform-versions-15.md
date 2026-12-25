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
