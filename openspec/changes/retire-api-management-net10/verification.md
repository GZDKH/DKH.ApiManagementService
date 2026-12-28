# ApiManagement SDK verification

## Local working-tree rehearsal

SDK 11.0.101 built all seven projects on net11.0 over af284544. The public 1.10.0 archive obtained via GitLab NuGet had SHA256 `c557ecff55ae0c03ac82cca51a8d1057630ac88877ff169e41d006046d70d30d`. It supplied only a net10.0 DLL. No owner .proto changed. The 12 compiled inputs produced 24 C# sources identical to the original net11.0 build. Five historical schemas remain outside compilation.

The following checks used the working tree before the first source commit. Its nuspec records the base commit `af28454467c5169ea55c776ab30969b44b4f596c`. This evidence covers that preliminary build only.

Packing in Release with both publisher arguments set to 2.0.0 produced archive SHA256 `87c8caa3e5cb9178b0da134be3736f79dfb68e3b6acdd8610665ac9f59e118fb` and DLL SHA256 `14e2947903ee4796591813a9bf56d8d2eca75b0d2b1697cf4c62bcf76fc208f0`. The only library and dependency group target net11.0. The 111 exported types, declared public member signatures, constants and 12 serialized protobuf file descriptors matched the registry baseline. A net10.0 restore pinned to [2.0.0] failed with NU1202 as expected.

Each isolated consumer snapshot changed only the central SDK pin. Release solution builds succeeded and the API manifests selected 2.0.0 under lib/net11.0. Each output DLL matched the candidate bytes.

| Consumer | Tested main |
| --- | --- |
| gateways/DKH.AdminGateway | `dbd202bc1f3163dab92aaf383dedc442064c0601` |
| services/DKH.AssistantService | `5a9f4d0d5c98e04f3a3e3c224dfcf5b90f0d9b71` |
| services/DKH.EngagementService | `1ad4b2852c60a8db40eb580c6211d8ea567d0fc1` |
| gateways/DKH.McpGateway | `3d14d5f1d60adbd06733dad9e8eb6de922c4ba77` |
| services/DKH.PaymentService | `522bc0f1819ae386ec64e0165c27057575325a71` |
| gateways/DKH.StorefrontGateway | `bb9091210bf07199ce0c88e66d09942df82ad488` |
| services/DKH.SubscriptionService | `80a5032f8ebf2c39c79e76f2459b87b15b90b377` |

## Exact source and publication checks

For the reviewed commit, require a clean checkout and a fresh Release pack with both version arguments, the public HTTPS repository URL and git repository type. Verify the nuspec commit equals HEAD. Compare public API and serialized descriptors against the registry baseline and rebuild the consumer solutions from an isolated cache. Record the source commit, archive and DLL hashes and receiving revisions in [issue #19](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/issues/19) and [MR !229](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/merge_requests/229). Repeat against the protected publication after merge.

## Service verification

GitLab CI lint, audited restore, formatting, Release and EF CLI 11.0.0 model checks passed. The ARM64 BuildKit rehearsal produced image `0b694e7661bc`, UID 1654 and runtimes 11.0.1. The image uses the reviewed net11.0 assembly with the local 1.0.0 identity. Docker no longer copies the deleted compatibility file. The restore helpers, temporary secret mounts, key handling and scope checks did not change. The integration tests and key, scope and authorization regression checks passed.

## Compiler and local checks

The [four earlier failures](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/issues/19#note_174653) reproduced the old compiler restriction. The [accepted v2 bundle](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/issues/344#note_175426) passed offline byte admission against manifest SHA256 `f3a11bd67209ec4ecbc91d18a7f41a228e80b5a4e821685334bd233f50883c2d`. The four-file Engine directory passes direct verification with scripts/a71-engine-bundle.py from AgentRules 637cef23. The parent A71/.gitattributes keeps text conversion disabled for all four files. All three members match the corresponding Commerce sources at `2eb669b15878e7513aeeb37fe015c3602b32711c` byte for byte. The kernel is unchanged. Only the test project imports the bundle.

With this profile, SDK 11.0.101 restored the solution and Release built with zero warnings and errors. All 43 unit and architecture tests and 28 integration tests passed without skips, including the TransportInventoryTests controls. Formatting, EF CLI 11.0.0 model verification and CI lint passed. Runtime and package inputs were unchanged by the bundle update.

The API restore selected no DKH runtime DLL from lib/net10.0. The test projects still select those assets for DKH.Platform.IntegrationTesting and DKH.Platform.Grpc.IntegrationTesting 1.0.2 and transitive DKH.Platform.MultiTenancy 1.1.0, tracked under [Infrastructure #221](https://gitlab.xnata.com/gzdkh/infra/DKH.Infrastructure/-/issues/221). Verify those replacements separately. The protected package, receiving builds against that publication, deployment and live service remain unverified.
