# Source review and research gate

Pinned source trees: SonarSource/sonar-dotnet a3e4c25b7981c39cef7a6791f4033e87f670be4e; meziantou/Meziantou.Analyzer e9d620a0ca2ab3313d982e40f1c9eb2feea5e86e.

Reviewed Sonar core rules AlwaysSetDateTimeKindBase (constructor parameters), AvoidDateTimeNowForBenchmarkingBase (direct Now subtraction), DoNotUseDateTimeNowBase (member access), UseDateTimeOffsetInsteadOfDateTimeBase (construction/member access), UseFindSystemTimeZoneByIdBase (specific conversion APIs), DateTimeFormatShouldNotBeHardcodedBase (format arguments), UseUnixEpochBase (epoch construction). Meziantou source review includes UnixEpoch, TimeProvider overload and interface rules, TimeSpan.Zero. These support prioritizing value provenance over broad API restrictions. See competitive-baseline-results.md for executable evidence.

Decision approved by project owner: proceed to engine implementation. Research gate sufficient for development, not an exhaustive source audit or proof of market demand. Remaining competitor configuration/source coverage and independent demand validation proceed separately. No general superiority claim.
