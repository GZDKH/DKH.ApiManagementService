# ApiManagement SDK verification

## Local release candidate

SDK 11.0.101 built all seven projects on net11.0 over af284544. The public 1.10.0 archive obtained via GitLab NuGet had SHA256 `c557ecff55ae0c03ac82cca51a8d1057630ac88877ff169e41d006046d70d30d`. It supplied only a net10.0 DLL. No owner .proto changed. The 12 compiled inputs produced 24 C# sources identical to the original net11.0 build. Five historical schemas remain outside compilation.

Packing in Release with both publisher arguments set to 2.0.0 produced archive SHA256 `87c8caa3e5cb9178b0da134be3736f79dfb68e3b6acdd8610665ac9f59e118fb` and DLL SHA256 `14e2947903ee4796591813a9bf56d8d2eca75b0d2b1697cf4c62bcf76fc208f0`. The only library and dependency group target net11.0. The 111 exported types, declared public member signatures, constants and 12 serialized protobuf file descriptors matched the registry baseline. A net10.0 restore pinned to [2.0.0] failed with NU1202 as expected.

Each isolated consumer snapshot changed only the central SDK pin. Release solution builds succeeded and the API manifests selected 2.0.0 under lib/net11.0. Each output DLL matched the candidate bytes.

| Consumer | Tested main |
| --- | --- |
| gateways/DKH.AdminGateway | `6827ba6ab157ab8eb1d564d31c6502c95c983234` |
| services/DKH.AssistantService | `5a9f4d0d5c98e04f3a3e3c224dfcf5b90f0d9b71` |
| services/DKH.EngagementService | `9ccbbac77a3b6e9bd0e58d179ed1708662d17ef0` |
| gateways/DKH.McpGateway | `70fa57f55bd6bd156f35648a2d9727cffb50e0f6` |
| services/DKH.PaymentService | `522bc0f1819ae386ec64e0165c27057575325a71` |
| gateways/DKH.StorefrontGateway | `461049714ec2f486307867a823e5001be5ea2766` |
| services/DKH.SubscriptionService | `80f026f458fdb34444b06a5555d4da3a5a44a5ef` |

## Service verification

GitLab CI lint, audited restore, formatting, Release and EF CLI 11.0.0 model checks passed. The ARM64 BuildKit rehearsal produced image `0b694e7661bc`, UID 1654 and runtimes 11.0.1. The image uses the reviewed net11.0 assembly with the local 1.0.0 identity. Docker no longer copies the deleted compatibility file. The restore helpers, temporary secret mounts, key handling and scope checks did not change. The integration tests and key, scope and authorization regression checks passed.

Full qualification is blocked. All 28 integration tests passed, 39 other tests passed and four A7.1 TransportInventoryTests rejected the single target. [Reproduction and dependencies](https://gitlab.xnata.com/gzdkh/services/DKH.ApiManagementService/-/issues/19#note_174653) identify the old dual-target constraint and the test-only Platform assets. Keep the existing frozen checks until the accepted [AgentRules publication](https://gitlab.xnata.com/gzdkh/agents/DKH.AgentRules/-/issues/344) is available. The actual protected package, receiving builds and live service remain unverified.
