# Changelog

## [4.1.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v4.1.0...v4.1.1) (2027-01-01)


### Performance Improvements

* reuse the timeout source, pin pending and failure allocations ([#330](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/330)) ([e414ead](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/e414ead9f12d845ec205065255b2fe6cfb09dc0d))

## [4.1.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v4.0.1...v4.1.0) (2026-11-23)


### Features

* depend on ZeroAlloc.StateMachine 1.8.2 and expose CircuitBreakerFsm.Restore ([#312](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/312)) ([24e678d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/24e678d3af3ec569c010bcfb9ab0115980c0c7bd))

## [4.0.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v4.0.0...v4.0.1) (2026-11-22)


### Bug Fixes

* build the generator against Roslyn 5.0 so every .NET 10 SDK loads it ([#305](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/305)) ([4682fb6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/4682fb679c6a9a601feeafa95852185d62b8c20e))

## [4.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.5.1...v4.0.0) (2026-11-21)


### ⚠ BREAKING CHANGES

* net8.0 and net9.0 assets are no longer shipped; an exception RetryOnException declines is now rethrown unchanged by default instead of wrapped in ResilienceException, and RethrowDeclined = false restores the wrapper; ZR0013 now also reports RethrowDeclined = false where it has no effect; the package no longer depends on Microsoft.Extensions.DependencyInjection.Abstractions, so a project calling the generated Add{Service}Resilience must reference it itself. See the migration notes in the release and in docs/guides/migrating-to-v4.md.

### Features

* drop the Microsoft.Extensions.DependencyInjection.Abstractions package dependency ([4626e9d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/4626e9d30b555cce144073d65385c4be59590e5b))
* report ZR0013 for a RethrowDeclined set to either value where it has no effect ([4626e9d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/4626e9d30b555cce144073d65385c4be59590e5b))
* rethrow declined exceptions by default, RethrowDeclined = false keeps the wrapper ([4626e9d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/4626e9d30b555cce144073d65385c4be59590e5b))
* target net10.0 and net11.0, drop net8.0 and net9.0 ([4626e9d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/4626e9d30b555cce144073d65385c4be59590e5b))

## [3.5.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.5.0...v3.5.1) (2026-11-16)


### Bug Fixes

* embed PDBs so Go to Definition shows the package source ([#294](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/294)) ([1fba454](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/1fba454b67919c66758688ceae148f5b98f67cf1))

## [3.5.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.4.1...v3.5.0) (2026-11-11)


### Features

* add net11.0 support ([#279](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/279)) ([456b786](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/456b78619cd86432e5c7f77c67b14d0dc443657f))


### Documentation

* add context7.json to claim the library on Context7 ([#275](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/275)) ([afdb451](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/afdb4517b130c5cfc10ff0c44bfbe5b24190dc01))

## [3.4.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.4.0...v3.4.1) (2026-11-06)


### Bug Fixes

* report a total timeout as the Timeout policy, not Retry ([#268](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/268)) ([262f4c3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/262f4c320083ffe67d1af2557c74e4a76b854f2e)), closes [#263](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/263)

## [3.4.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.3.6...v3.4.0) (2026-10-25)


### Features

* retry an IAsyncEnumerable&lt;T&gt; method until its first item ([#256](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/256)) ([c70040e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/c70040e8e5cfde16f4578eb6db77d8293e1015b6))

## [3.3.6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.3.5...v3.3.6) (2026-10-21)


### Documentation

* re-run the benchmarks pinned, with three launches ([#249](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/249)) ([c1d9824](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/c1d9824ee00f6ba3049bc2316a0f46d2f9a6652d))

## [3.3.5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.3.4...v3.3.5) (2026-10-16)


### Documentation

* rewrite the readme as a product page ([#235](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/235)) ([73688dc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/73688dcd50c3ddb78f16a4cff57ecaf16a9c9eb9))

## [3.3.4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.3.3...v3.3.4) (2026-10-15)


### Documentation

* correct readme policy order and retry benchmark explanation ([#227](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/227)) ([a1d196d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/a1d196d23420d3931ee31e5ac390e1d1d35c35eb))
* publish benchmark speed as same-run ratios only ([#231](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/231)) ([573a10c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/573a10c2ceaa17c48b87b217fe340bf8e4cef38f))
* re-measure the polly comparison and correct the cb-open narrative ([#230](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/230)) ([84334b8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/84334b897890e15cffb2a715c14cc01c4bf004ae)), closes [#226](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/226)


### Tests

* gate happy-path allocations with AllocationGate ([#229](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/229)) ([daf7df3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/daf7df31fdd5dde9833a3e434e02c8a19ae4b176)), closes [#225](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/225)

## [3.3.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.3.2...v3.3.3) (2026-10-12)


### Refactoring

* remove NetFabric.Hyperlinq.Analyzer ([#221](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/221)) ([cc9da50](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/cc9da507b1458a01b9e98edc69605ec799f4b9cf))

## [3.3.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.3.1...v3.3.2) (2026-10-11)


### Tests

* assert happy-path allocations and run every policy proxy under AOT ([#218](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/218)) ([d2c07ea](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/d2c07ea2868f65b04e46875de47d0e2546eaddac)), closes [#217](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/217)

## [3.3.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.3.0...v3.3.1) (2026-09-30)


### Bug Fixes

* emit the DI extensions only when IServiceCollection is referenced ([#206](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/206)) ([ff4228c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/ff4228c321f2a55560a5ae8135147980774cd767)), closes [#200](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/200)
* **generator:** qualify the generated names of same-named nested interfaces ([#211](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/211)) ([c5aea92](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/c5aea9236aa0e3ef57969f293f76e0f1bb46a685)), closes [#209](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/209)
* name generated files after the interface's namespace and containing types ([#210](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/210)) ([bcd97bf](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/bcd97bf27af20fe1ddf813717bcce1e70f5d9e48)), closes [#208](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/208)

## [3.3.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.2.0...v3.3.0) (2026-09-27)


### Features

* **core:** add RethrowDeclined to rethrow exceptions RetryOnException declines ([e0a42fc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/e0a42fce763a2d3314dde2458404e29a41bcbc91))
* **core:** let CircuitBreakerPolicy take a TimeProvider ([#194](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/194)) ([58cf4c3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/58cf4c3b785b008d7f179c3b4776b19dc4ee6a85)), closes [#192](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/192)
* **generator:** warn with ZR0013 when RethrowDeclined has no effect ([e0a42fc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/e0a42fce763a2d3314dde2458404e29a41bcbc91))
* pass the retry attempt number to a [RetryAttempt] parameter ([#202](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/202)) ([5e9165f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/5e9165f385acc3d8bb3a7bfd378469441a1fdcd0))


### Bug Fixes

* **core:** stop declaring package dependencies nothing uses ([#201](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/201)) ([91bbfd6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/91bbfd69588ce39bf5db7edcb18f6b76db3da8ba))


### Tests

* make the timeout integration tests deterministic ([#190](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/190)) ([85d9aaf](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/85d9aaf3c4ff9108da8e77da7a856dce7956019c)), closes [#188](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/188)

## [3.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.1.0...v3.2.0) (2026-09-26)


### Features

* **generator:** retry a failed Result chosen by RetryWhen, and filter exceptions with RetryOnException ([a42f006](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/a42f0068b3ef63ecbaa89992ce998f07f5e26b34))
* **generator:** take the retry delay from the failure with DelayHint, capped by MaxDelayMs ([a42f006](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/a42f0068b3ef63ecbaa89992ce998f07f5e26b34))


### Bug Fixes

* **generator:** end the retry loop through exhaustion when the total timeout fires during a backoff wait ([a42f006](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/a42f0068b3ef63ecbaa89992ce998f07f5e26b34))
* **generator:** propagate caller cancellation from the retry loop and from guarded single calls ([a42f006](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/a42f0068b3ef63ecbaa89992ce998f07f5e26b34))

## [3.1.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v3.0.0...v3.1.0) (2026-09-25)


### Features

* **generator:** add opt-in internal accessibility for generated entry points ([#176](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/176)) ([ab85042](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/ab85042371ef1946bb9143a7f247829e187434e4)), closes [#152](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/152)

## [3.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v2.0.1...v3.0.0) (2026-09-25)


### ⚠ BREAKING CHANGES

* **generator:** interfaces whose members are all inherited now get proxies, and shapes the generator cannot support on them are ZR0003 or ZR0007 errors instead of being silently skipped; default-implemented members are forwarded to the inner instance.

### Features

* **generator:** forward inherited and default-implemented interface members ([#174](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/174)) ([1729449](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/172944922d0e827c37c122b463445d783fcbe3f8))

## [2.0.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v2.0.0...v2.0.1) (2026-09-25)


### Bug Fixes

* **generator:** forward interface properties, indexers and events ([#170](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/170)) ([3538f5d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/3538f5d0f754310a03c9a275f871ca8b2f82c571)), closes [#168](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/168)

## [2.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.3.8...v2.0.0) (2026-09-24)


### ⚠ BREAKING CHANGES

* generate a per-interface policy set ([#162](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/162))

### Features

* generate a per-interface policy set ([#162](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/162)) ([89d41f3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/89d41f38c008d7f9c60bc293301fb01701570f7d))
* **generator:** report invalid policy attribute values as ZR0004 ([#167](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/167)) ([cd0f04a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/cd0f04a0104abf0a1621b70436818aa3aade05e3))


### Bug Fixes

* **core:** cap retry backoff so large attempt counts cannot overflow ([#165](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/165)) ([096d1f3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/096d1f36eecfd24476158dc6c66a356a32564580)), closes [#160](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/160)
* **generator:** forward unattributed overloads of a method with a policy ([#166](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/166)) ([f615170](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/f6151702b05ebdab0aa49b0f7b14d14203994353)), closes [#159](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/159)

## [1.3.8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.3.7...v1.3.8) (2026-09-24)


### Bug Fixes

* compile proxies for methods returning void, ValueTask or Task ([#157](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/157)) ([76bf77c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/76bf77c8e785deb8c2375c46a6c915c3a2a0383e)), closes [#156](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/156)

## [1.3.7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.3.6...v1.3.7) (2026-09-24)


### Bug Fixes

* generate a proxy for interfaces with policy attributes only on methods ([#153](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/153)) ([12048f0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/12048f08717be891166885ee3e4075a15f415577))
* return failures from sync Result methods and UnitResult&lt;E&gt; ([#154](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/154)) ([8bfd667](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/8bfd66733ead70decfed6ea707735b85f85b4a4d)), closes [#151](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/151)

## [1.3.6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.3.5...v1.3.6) (2026-09-24)


### Bug Fixes

* return a failure of the method's own Result type ([#148](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/148)) ([25df178](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/25df1785d6911f836366caf824ffa02494fe9dea)), closes [#141](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/141)

## [1.3.5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.3.4...v1.3.5) (2026-09-24)


### Bug Fixes

* generated DI extension follows the interface's accessibility ([#146](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/146)) ([598ca6f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/598ca6f63e7b366bdbc172318497df151f3aa247)), closes [#145](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/145)

## [1.3.4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.3.3...v1.3.4) (2026-09-20)


### Bug Fixes

* **ci:** pin the SDK floor at the .NET 10 GA band, not the newest patch ([#131](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/131)) ([61084e0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/61084e00f689c3955ae8fd24329e89c5f9b29e13))
* drop the project reference that points outside the repository ([#129](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/129)) ([abe8060](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/abe806015f0f77c2c10dfe646b1942207e98857b))

## [1.3.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.3.2...v1.3.3) (2026-09-20)


### Bug Fixes

* declare current sibling package versions ([#127](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/127)) ([4513e6b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/4513e6b4e97de4ab859ebf1e925539bf4a0b21c5))

## [1.3.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.3.1...v1.3.2) (2026-09-19)


### Bug Fixes

* **ci:** stamp the assembly version when publishing from a manifest ([#122](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/122)) ([a3c932c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/a3c932c4cd2f20576c0d75698d97631d364b27ed))

## [1.3.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.3.0...v1.3.1) (2026-08-12)


### Bug Fixes

* inject the clock into RateLimiter, making refill tests deterministic ([#61](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/61)) ([d19d134](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/d19d134eb01bea5f53d7a2676b45057ebe94b060))

## [1.3.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.2.2...v1.3.0) (2026-05-13)


### Features

* **benchmarks:** add Polly v8 as competitor ([#35](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/35)) ([65d4534](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/65d453490fcf66d910eddf7b2abdba32c63bb9fb))

## [1.2.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.2.1...v1.2.2) (2026-05-12)


### Bug Fixes

* **readme:** absolute GitHub URLs so nuget.org links resolve ([#33](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/33)) ([3a96825](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/3a9682575d250f42e060bfd3ae329468c76bf530))

## [1.2.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.2.0...v1.2.1) (2026-05-03)


### Bug Fixes

* **release-please:** drop pre-major flags (package is post-1.0) ([#28](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/28)) ([53a2174](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/53a2174c65b8eef51153721bc2a3fd3c72a8e86b))

## [1.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.1.3...v1.2.0) (2026-05-01)


### Features

* lock public API surface (PublicApiAnalyzers + api-compat gate) ([#26](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/26)) ([75467d7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/75467d7aa5677826c18ccce232f0450cdb36dfae))

## [1.1.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.1.2...v1.1.3) (2026-04-30)


### Bug Fixes

* stop publishing broken stand-alone generator nupkg ([66ee0d4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/66ee0d48b871f10c72bcf3ee1968181c27e45456))
* stop publishing broken stand-alone generator nupkg ([bf9ae2c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/bf9ae2cc941fbbe66bbaab333bbec92fdb7d7e0a))

## [1.1.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.1.1...v1.1.2) (2026-04-29)


### Documentation

* **readme:** standardize 5-badge set ([dc79e5e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/dc79e5e32fecfa13f5845c37c66f3e714f52194b))
* **readme:** standardize 5-badge set (NuGet/Build/License/AOT/Sponsors) ([3042b67](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/3042b6754272908f514f60e7fe936f9bd8940675))

## [1.1.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.1.0...v1.1.1) (2026-04-28)


### Documentation

* add GitHub Sponsors badge to README ([acdc4e3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/acdc4e359dff148e04e6648ca10a15f3def285e6))
* add GitHub Sponsors badge to README ([562924e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/562924e375b55967e8a5b5684e9d44f5000b758b))

## [1.1.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.0.3...v1.1.0) (2026-04-24)


### Features

* non-throwing Result path + cross-repo NuGet isolation ([#17](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/17)) ([82813e0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/82813e01b743b6f1c3ef507faefe0b6997dc84cd))

## [1.0.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.0.2...v1.0.3) (2026-04-23)


### Bug Fixes

* **generator:** annotate TImpl with [DynamicallyAccessedMembers] on Add{Service}Resilience ([#11](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/11)) ([eccaae9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/eccaae96e09b172640bc14f6ac4c1949e68f69c8))

## [1.0.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.0.1...v1.0.2) (2026-04-22)


### Bug Fixes

* **packaging:** ensure 1.0.1 package reaches NuGet ([2ebe8de](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/2ebe8de8a69b31f37e1a45348e07ae63b9e8cf5c))

## [1.0.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/compare/v1.0.0...v1.0.1) (2026-04-22)


### Bug Fixes

* **packaging:** publish Z logo icon to NuGet ([#4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/issues/4)) ([b5eb301](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/b5eb301c016840665b34709600efb6f22e7d0f45))

## 1.0.0 (2026-04-19)


### Features

* **benchmarks:** add 5 missing scenarios; fix ReferenceOutputAssembly ([2e11bd7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/2e11bd798802719b2477436d2f75b82382ccb1f3))
* **benchmarks:** add BenchmarkDotNet project with baseline and policy benchmarks ([fd54402](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/fd544025da7f6f2d99a499ace09ace90b9c53f4d))
* **core:** add policy attribute types and ResilienceException ([d9a967c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/d9a967c74b13e21e0a1d6347136d6632efafbe36))
* **core:** add policy objects (CircuitBreakerFsm, CircuitBreakerPolicy, RateLimiter, RetryPolicy, TimeoutPolicy) ([38043aa](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/38043aa12441bba552236ce47cbc61609b653a5e))
* **generator:** add ResilienceGenerator parsing pipeline ([a400ef9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/a400ef981e94fc44f03ee7d7e371564fe478aec8))
* **generator:** add ResilienceModel and diagnostics (ZR0001, ZR0002) ([059f832](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/059f83230335623c520df99707e66fb151c8a779))
* **generator:** add ResilienceWriter — proxy class and DI extension emission ([95ac743](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/95ac743df839925512e3e7394af9f61bde8d5f1d))


### Bug Fixes

* **core:** fix timer race in CircuitBreakerPolicy and token CAS race in RateLimiter ([1e67667](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/1e676678d6ab63188075f9f690543fe7fd3d09ae))
* **core:** require MaxPerSecond, add missing XML docs on ResiliencePolicy and ResilienceException ([24b26a6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/24b26a6c7c2fdc612668e3bbd4223a549289c4e4))
* **generator:** bake retry config as literals per-method to honour method-level overrides ([7416b4a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/7416b4ac32ca64805a2bcec2c1510ca6f413b12c))
* **generator:** fix retry catch filter; store CT param name in model; use Thread.Sleep for sync retry ([82a716f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/82a716f0e6c23ca576b4d7d2d374b917c1d009e2))
* **generator:** skip empty try/catch in single-call path; fix xUnit1031 in rate-limit test ([3ef4dba](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/3ef4dbaa56d96628b4ece4429662a5df0727bdd9))
* **generator:** use FullyQualifiedFormat in SignaturesMatch; add fallback comment; minor cleanup ([f448cf6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/f448cf6e277826f62118646f0a61a2d214fdfa4a))


### Refactoring

* **generator:** use RateLimitScope enum; remove redundant FallbackMethod from CircuitBreakerConfig ([96bd935](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/96bd9350a780034ef96f67ca1d2cf8b80b976829))


### Documentation

* add documentation stubs (getting-started, attributes, performance) ([4f7c41b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/4f7c41b3e2722ee782c505663ad420a3ee5b7fbf))
* add extensive documentation matching ZeroAlloc.StateMachine quality ([226bdf7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/226bdf7854978d00e224f518162140266f403d99))


### Tests

* **core:** add policy unit tests and proxy integration tests ([c789afa](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/c789afa80d8984e21034089cd3ed02743ec48b01))
* **core:** add timeout, halfOpenProbes, DI registration, and CB no-fallback tests ([d2f4dd7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/d2f4dd76e98f26e7cb83b59bd7468a9e5aaa4774))
* **generator:** add snapshot and diagnostic tests ([157f1e6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Resilience/commit/157f1e62b148fbe0f4b4f20ab36f8abb9e1ca092))

## Changelog

All notable changes to this project will be documented in this file.

See [Conventional Commits](https://conventionalcommits.org) for commit guidelines.
