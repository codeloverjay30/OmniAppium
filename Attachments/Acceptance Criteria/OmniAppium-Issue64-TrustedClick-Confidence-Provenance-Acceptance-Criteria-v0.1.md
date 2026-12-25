# OmniAppium Issue #64 --- Trusted Click Confidence Provenance

**Document:** Acceptance Criteria\
**Version:** v0.1\
**Status:** Draft\
**Related issue:** #64 --- Trusted Click Confidence Provenance: Ensure
Confidence Comes from the Current OCR Target\
**Primary execution path:** `JsonPlannerTrustedClickRequestProvider` →
`TrustedGroundedClickService` → authorization chain →
`GroundedClickValidator`

------------------------------------------------------------------------

## 1. Purpose

Ensure that Trusted Click authorization uses the confidence value
produced by the actual OCR result for the current grounded target.

An externally supplied JSON `Confidence` value must not replace,
elevate, or otherwise determine the confidence value used by
`GroundedClickValidator`.

Example:

-   Actual OCR target confidence: `0.85`
-   External JSON confidence: `0.999`
-   Existing validator rule: confidence must be finite and strictly
    greater than `0.99`

The expected behavior is that the validator receives `0.85` and rejects
the target. The external value `0.999` must not override the OCR result.

## 2. Scope

### In scope

-   Preserve OCR confidence when creating `OcrGroundedTarget`.
-   Preserve the association between a grounded target and its source
    OCR confidence.
-   Ensure the primary Trusted Click execution path uses the current
    target's confidence.
-   Prevent external JSON confidence from becoming authoritative
    authorization evidence.
-   Verify rejection behavior and confirm that no click occurs after
    confidence rejection.
-   Verify a valid high-confidence scenario.
-   Provide traceable diagnostics for confidence mismatches where
    applicable.

### Out of scope

-   PromptNavigation Guard target and neighborhood stability rules
    (Issue #63).
-   Changes to the OCR confidence calculation algorithm.
-   Replacing `JsonPlannerTrustedClickRequestProvider` with another
    Provider implementation.
-   Changing the existing confidence threshold without separate
    justification and review.
-   General changes to click geometry, freshness, approval, signature,
    or other authorization gates, except where needed to isolate and
    test confidence provenance.

## 3. Authoritative Confidence Rule

**The `Confidence` stored on the current `OcrGroundedTarget` is the
authoritative OCR confidence for Trusted Click authorization.**

The value must originate from the corresponding OCR line and be
preserved by `OcrGroundedSnapshotFactory`.

The external JSON request's `Confidence` field is not authoritative. If
retained for compatibility, consistency checking, or diagnostics, it
must never be passed as the confidence value used to authorize the
click.

The primary implementation path to verify is:

``` text
JsonPlannerTrustedClickRequestProvider
    → TrustedGroundedClickService
        → authorization service chain
            → GroundedClickValidator
```

## 4. Acceptance Criteria

### AC-01 --- Grounded target stores OCR confidence

-   [ ] `OcrGroundedTarget` exposes a `Confidence` property.
-   [ ] The value represents the confidence of the OCR line associated
    with that target.
-   [ ] The confidence remains associated with the correct target; it
    must not be taken from another OCR line or target.

**Required evidence:** A focused unit test showing that a target
receives the confidence value of its corresponding source OCR line.

### AC-02 --- Snapshot factory preserves confidence

-   [ ] `OcrGroundedSnapshotFactory.Create()` copies the source OCR
    line's confidence into the corresponding `OcrGroundedTarget`.
-   [ ] Snapshot creation does not silently discard, replace, or
    recompute the source confidence.

**Required evidence:** A unit test that supplies OCR lines with
distinguishable confidence values and verifies that the resulting
targets preserve the correct values.

### AC-03 --- Provider validates request identity without trusting external confidence

-   [ ] `JsonPlannerTrustedClickRequestProvider` continues validating
    the approved snapshot and target identity according to the existing
    contract.
-   [ ] The external JSON `Confidence` value is not treated as evidence
    of the current OCR target's confidence.
-   [ ] Any retained external confidence value is used only for
    explicitly documented non-authoritative purposes.

**Required evidence:** A Provider-level test demonstrating that changing
the external JSON confidence cannot change the authoritative confidence
associated with the resolved grounded target.

### AC-04 --- Trusted Click service passes target confidence to authorization

-   [ ] `TrustedGroundedClickService` obtains the uniquely resolved
    current target.
-   [ ] The confidence passed into the authorization chain is
    `target.Confidence`.
-   [ ] `request.Confidence` is not used as the authoritative confidence
    argument.

**Required evidence:** A test that observes or captures the confidence
passed from `TrustedGroundedClickService` into the authorization chain
and proves it equals the resolved target's confidence.

### AC-05 --- External high confidence cannot override low OCR confidence

Given:

-   Actual OCR target confidence: `0.85`
-   External JSON confidence: `0.999`

Expected:

-   [ ] The authorization flow uses `0.85` as the authoritative
    confidence.
-   [ ] The external value `0.999` cannot elevate the target's
    confidence.
-   [ ] The request is rejected by confidence validation when all
    preceding authorization gates are configured to pass.

**Required evidence:** An integration test exercising the primary
execution path and isolating confidence validation as the rejection
reason.

### AC-06 --- Validator receives and rejects the actual low confidence

Given:

-   Actual OCR target confidence: `0.85`
-   External JSON confidence: `0.999`
-   Existing validator rule: confidence must be finite and strictly
    greater than `0.99`

Expected:

-   [ ] `GroundedClickValidator` receives `0.85`, not `0.999`.
-   [ ] The validator rejects the request because `0.85` does not exceed
    `0.99`.
-   [ ] The test verifies the value received by the validator or an
    equivalent observable authorization boundary.

**Required evidence:** An assertion on the confidence value reaching the
validator/authorization boundary, together with evidence that confidence
validation caused the rejection. An arbitrary exception from an earlier
gate is insufficient.

### AC-07 --- No click occurs after confidence rejection

Given a request rejected because the actual OCR target confidence is
insufficient:

-   [ ] The click executor is not invoked.
-   [ ] No click dispatch is recorded.
-   [ ] The test distinguishes "authorization rejected before dispatch"
    from "a click was dispatched and later reported as failed."

**Required evidence:** A spy, mock, or equivalent observable
click-execution boundary with an assertion that its invocation count is
zero.

### AC-08 --- Valid high-confidence scenario remains valid

Given:

-   Actual OCR target confidence: `0.999`
-   External JSON confidence: `0.999`
-   All other required approval, integrity, identity, freshness,
    geometry, and authorization conditions are valid

Expected:

-   [ ] The authorization flow uses the target's actual confidence
    (`0.999`).
-   [ ] Confidence validation does not reject the request.
-   [ ] The request can continue through the remaining authorization and
    execution stages.

**Required evidence:** An integration test verifying the expected
downstream behavior. Absence of an exception alone is insufficient.

### AC-09 --- External confidence mismatch is diagnosable

Given that the external JSON confidence differs from the current OCR
target confidence:

-   [ ] The implementation provides traceable diagnostics if mismatch
    reporting is part of the selected design.
-   [ ] Diagnostics identify the relevant target and explain that the
    external value is non-authoritative.
-   [ ] Diagnostic output does not describe the external value as
    verified OCR confidence.
-   [ ] Diagnostic behavior does not alter the authoritative confidence
    used for authorization.

**Required evidence:** A test verifying the diagnostic event or result
for a mismatch, if mismatch diagnostics are implemented.

## 5. Required Test Matrix

  ---------------------------------------------------------------------------
  ID               Actual OCR   External JSON        Expected Expected result
                   confidence      confidence confidence used
                                                          for
                                                authorization
  ----------- --------------- --------------- --------------- ---------------
  T-01                   0.85           0.999            0.85 Reject at
                                                              confidence
                                                              validation; no
                                                              click

  T-02                  0.999           0.999           0.999 Confidence
                                                              validation
                                                              passes;
                                                              continue
                                                              authorization

  T-03                  0.999            0.85           0.999 Must not reject
                                                              solely because
                                                              external
                                                              confidence is
                                                              lower

  T-04                   0.99           0.999            0.99 Reject;
                                                              threshold is
                                                              strictly
                                                              greater than
                                                              0.99

  T-05                    NaN           0.999             NaN Reject as
                                                              non-finite; no
                                                              click

  T-06               Positive           0.999        Positive Reject as
                     Infinity                        Infinity non-finite; no
                                                              click
  ---------------------------------------------------------------------------

**Note:** T-05 and T-06 must be feasible through the actual
target/snapshot construction path. If the upstream OCR model or data
contract prevents such values, test the validator's non-finite handling
separately and document the limitation. Do not claim end-to-end coverage
that the test does not provide.

## 6. Test Design Requirements

1.  Tests for this provenance defect must exercise the primary path:
    `JsonPlannerTrustedClickRequestProvider` →
    `TrustedGroundedClickService` → authorization chain →
    `GroundedClickValidator`.
2.  Do not use a different Provider implementation as a substitute for
    testing the primary path.
3.  Configure approval, snapshot identity, hashes/signatures, freshness,
    target uniqueness, geometry, and other preceding gates so they pass
    when the test intends to reach confidence validation.
4.  Assert the confidence value at the validator or an equivalent
    observable boundary.
5.  For rejection tests, assert that the click executor was not invoked.
6.  For positive tests, assert the expected downstream continuation;
    absence of an exception alone is insufficient.
7.  Keep unit tests focused on individual transformations and
    integration tests focused on the complete primary execution path.

## 7. Existing Rule to Preserve

The current confidence validation rule is:

``` csharp
if (!float.IsFinite(confidence) || confidence <= 0.99f)
{
    throw new InvalidOperationException(...);
}
```

Therefore:

-   Confidence must be finite.
-   Confidence must be strictly greater than `0.99`.
-   `0.99` is rejected.
-   `NaN`, positive infinity, and negative infinity are rejected.

This issue does not authorize changing that threshold.

## 8. Completion Evidence

Before marking this issue complete, attach or reference:

-   [ ] Implementation diff showing confidence preservation in
    `OcrGroundedTarget` and `OcrGroundedSnapshotFactory`.
-   [ ] Implementation diff showing `TrustedGroundedClickService` uses
    `target.Confidence`.
-   [ ] Tests covering AC-01 through AC-04.
-   [ ] Primary-path integration test covering the
    low-OCR/high-external-confidence defect (AC-05 and AC-06).
-   [ ] Evidence that no click is executed after confidence rejection
    (AC-07).
-   [ ] Positive high-confidence test (AC-08).
-   [ ] Diagnostic test or an explicit documented decision about
    mismatch diagnostics (AC-09).
-   [ ] Test run results, including the command used and pass/fail
    summary.

## 9. Completion Rule

Issue #64 may be marked complete only when all mandatory acceptance
criteria are supported by test evidence.

A passing test run alone is insufficient if the tests do not prove that
the actual OCR target confidence reaches `GroundedClickValidator` and
that an external JSON value cannot override it.
