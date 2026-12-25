# Platform package integration

[gzdkh/services/DKH.ApiManagementService#16](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/issues/16) records the integration of the following package updates into `d1f3c3e2c79596c6249bf9d12f973cf896f4ef2b`. Each branch contains a single commit that changes only package versions. The target already contains each requested version or a later one.

Each merge preserves the target tree. The SHA-256 of `Directory.Packages.props` is `54044eeef024406de5b5d18c758f848ae5623adcf330ec44c1468d71ec696bcb`. The table identifies the exact commits for independent checks with `git diff <parent> <head> -- Directory.Packages.props`. Verify ancestry on the integration branch with `git merge-base --is-ancestor <head> HEAD`.

This record covers source integration only. The original Platform publishers retain their own verification requirements.

| MR | Parent | Head | Pins | Resolution |
| --- | --- | --- | ---: | --- |
| [!220](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/merge_requests/220) | `864fd1367b3c2ac8f116bbf7ad397881486c3e75` | `3c845edcabb060ceb6a834c450dc153393700198` | 3 | Identical merge result |
| [!221](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/merge_requests/221) | `b1a2f59651dc6a7014f5e77abb8cd7b7802026ad` | `6644c9f38181c1a05056acefb32f5f6adcdec8ba` | 4 | Identical merge result |
| [!222](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/merge_requests/222) | `b1a2f59651dc6a7014f5e77abb8cd7b7802026ad` | `e553ad26ae1b5d923996b4588f1e55e5e0d2b114` | 3 | Identical merge result |

## Version comparison

Each row lists a package, the highest version requested across these commits and the version retained on the integration branch.

| Package | Highest requested | Retained |
| --- | --- | --- |
| `DKH.Platform.Authorization.ResourceAccess.Contracts` | 0.5.1 | 0.5.1 |
| `DKH.Platform.Grpc` | 1.6.2 | 1.6.2 |
| `DKH.Platform.Grpc.Common` | 1.5.1 | 1.5.1 |
| `DKH.Platform.Telemetry` | 1.4.1 | 1.4.1 |
