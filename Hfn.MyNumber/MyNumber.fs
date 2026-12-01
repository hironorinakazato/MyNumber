namespace Hfn

/// <summary>
/// Provides functions for working with My Number (Japanese Individual Number).
/// </summary>
[<CompilationRepresentation(CompilationRepresentationFlags.ModuleSuffix)>]
module MyNumber =
    [<Literal>]
    let private checkDigitIncludedLength = 12

    [<Literal>]
    let private checkDigitExcludedLength = 11

    // Preallocated results so that calculateCheckDigit does not allocate on success.
    let private someCheckDigits = Array.init 10 Some

    // Numeric value of the character at index i ('0'-'9' -> 0-9; any other character -> outside 0-9).
    let inline private digitAt (input: string) (i: int) = int input[i] - int '0'

    // Negative (sign bit set) if and only if d is outside 0-9.
    let inline private outOfDigitRange (d: int) = d ||| (9 - d)

    // Computes the check digit of the first 11 characters of input.
    // Returns -1 if any of them is not an ASCII digit.
    // Assumes input is not null and has at least 11 characters.
    // Weights per digit from the left are 6,5,4,3,2,7,6,5,4,3,2
    // (i.e. 2,3,4,5,6,7,2,3,4,5,6 from the right).
    // The "Core" suffix follows the .NET convention for the inner implementation
    // behind a public member: the null and length checks are done by the callers.
    // Design note: returning `int voption` (named tryComputeCheckDigit) was also considered.
    // It produced identical results with zero allocations, but in a Release benchmark
    // (~10M calls) calculateCheckDigit was about 1.5x and hasValidCheckDigit about 1.2x slower
    // (roughly 1-2 ns per call), even when inlined. Since performance is the priority,
    // a plain int with -1 as the failure value is used instead.
    let private calculateCheckDigitCore (input: string) =
        // Read the highest index first so that the JIT can drop the remaining bounds checks.
        let d10 = digitAt input 10
        let d0 = digitAt input 0
        let d1 = digitAt input 1
        let d2 = digitAt input 2
        let d3 = digitAt input 3
        let d4 = digitAt input 4
        let d5 = digitAt input 5
        let d6 = digitAt input 6
        let d7 = digitAt input 7
        let d8 = digitAt input 8
        let d9 = digitAt input 9

        let invalid =
            outOfDigitRange d0 ||| outOfDigitRange d1 ||| outOfDigitRange d2 ||| outOfDigitRange d3
            ||| outOfDigitRange d4 ||| outOfDigitRange d5 ||| outOfDigitRange d6 ||| outOfDigitRange d7
            ||| outOfDigitRange d8 ||| outOfDigitRange d9 ||| outOfDigitRange d10

        if invalid < 0 then
            -1
        else
            let remainder =
                (6 * d0 + 5 * d1 + 4 * d2 + 3 * d3 + 2 * d4 + 7 * d5
                 + 6 * d6 + 5 * d7 + 4 * d8 + 3 * d9 + 2 * d10) % 11
            // 11 - remainder is 10 or 11 when remainder is 1 or 0; the check digit is then 0.
            if remainder <= 1 then 0 else 11 - remainder

    /// <summary>
    /// Calculates the check digit for a My Number (Japanese Individual Number).
    /// </summary>
    /// <param name="myNumberWithoutCheckDigit">A string representing the My Number without the check digit.</param>
    /// <returns>The calculated check digit (0-9) wrapped in Some, or None if the input is invalid.</returns>
    [<CompiledName("CalculateCheckDigit")>]
    let calculateCheckDigit (myNumberWithoutCheckDigit: string) : int option =
        if isNull myNumberWithoutCheckDigit || myNumberWithoutCheckDigit.Length <> checkDigitExcludedLength then
            None
        else
            let checkDigit = calculateCheckDigitCore myNumberWithoutCheckDigit
            if checkDigit < 0 then None else someCheckDigits[checkDigit]

    /// <summary>
    /// Determines whether the check digit of a My Number (Japanese Individual Number) is valid.
    /// </summary>
    /// <param name="myNumber">A string representing the My Number (Japanese Individual Number).</param>
    /// <returns>`true` if the check digit is valid; otherwise, `false`.</returns>
    [<CompiledName("HasValidCheckDigit")>]
    let hasValidCheckDigit (myNumber: string) : bool =
        if isNull myNumber || myNumber.Length <> checkDigitIncludedLength then
            false
        else
            let checkDigit = calculateCheckDigitCore myNumber
            // A non-digit 12th character maps outside 0-9, so it never equals a valid check digit.
            checkDigit >= 0 && digitAt myNumber checkDigitExcludedLength = checkDigit
