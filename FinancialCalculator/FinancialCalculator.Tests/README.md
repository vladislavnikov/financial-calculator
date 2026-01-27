# Документация на тестовете (FinancialCalculator.Tests)

## Обхват и цел

Този проект съдържа **unit тестове** за “ядрото” на калкулаторите (изчисления и валидации), реализирани в:

- `FinancialCalculator.Services` (`CreditUtils`, `RefinanceUtils`)
- `FinancialCalculator.Helper.Utils.Leasing` (`LeasingUtils`)
- `FinancialCalculator.Validation` (`CreditValidations`, `RefinanceValidations`)

Целта е да се гарантира, че при типични входни данни (**happy path**) се получават очакваните резултати, а при невалидни входове (**bad path**) се връщат грешки или се хвърля изключение.

## Технологии

- **.NET**: `net8.0`
- **Framework**: **xUnit** (`[Fact]`)
- **Test runner**: `Microsoft.NET.Test.Sdk`
- **Coverage collector**: `coverlet.collector` (по избор)

## Как да стартираш тестовете

От директорията на решението/проекта:

```bash
dotnet test .\FinancialCalculator\FinancialCalculator.Tests\FinancialCalculator.Tests.csproj
```

Ако искаш coverage (генерира се файл с резултати):

```bash
dotnet test .\FinancialCalculator\FinancialCalculator.Tests\FinancialCalculator.Tests.csproj --collect:"XPlat Code Coverage"
```

## Организация и именуване

Тестовете следват шаблон за имена:

`Method_Condition_ExpectedResult`

Напр. `Calculate_ZeroApr_HappyPath_ComputesExpectedTotals`, `Calculate_DownPaymentGreaterThanPrice_BadPath_Throws`.

## Списък и описание на тестовете

### Credit калкулатор

Файл: `CreditCalculatorTests.cs` (клас: `CreditCalculatorTests`)

- **`Calculate_ZeroApr_HappyPath_ComputesExpectedTotals`**
  - **Given**: главница `1200`, лихва `0%`, срок `12` месеца
  - **When**: `CreditUtils.Calculate(vm)`
  - **Then**: `MonthlyPayment = 100`, `TotalPaid = 1200`, `TotalInterest = 0`, `HasResult = true`

- **`Validate_NegativePrincipal_BadPath_ReturnsError`**
  - **Given**: `Principal = -1`
  - **When**: `CreditValidations.Validate(vm)`
  - **Then**: има поне една грешка с `Field == "Principal"` (т.е. `nameof(vm.Principal)`)

### Leasing калкулатор

Файл: `LeasingCalculatorTests.cs`

- **`Calculate_NoFees_ZeroOverpayment_HappyPath_ComputesExpectedResult`**
  - **Given**: цена с ДДС `1200`, първоначална вноска `200`, срок `10`, месечна `100`, без такси (`ProcessingFeeAmount = null`, `ProcessingFeePercent = null`)
  - **When**: `LeasingUtils.Calculate(vm)`
  - **Then**:
    - `FinancedAmount = 1000`
    - `ProcessingFee = 0`
    - `TotalInstallments = 1000`
    - `TotalPaid = 1200`
    - `OverpaymentAmount = 0`, `OverpaymentPercent = 0`
    - `ImpliedMonthlyRate = 0`, `ImpliedAnnualEffectiveRate = 0`

- **`Calculate_DownPaymentGreaterThanPrice_BadPath_Throws`**
  - **Given**: `PriceWithVat = 1200`, `DownPayment = 1200.01`, `Months = 10`, `MonthlyPayment = 100`
  - **When**: `LeasingUtils.Calculate(vm)`
  - **Then**: хвърля `ArgumentException`

### Refinance калкулатор

Файл: `RefinanceCalculatorTests.cs`

- **`Calculate_ZeroApr_NoFees_NoPenalty_HappyPath_ComputesExpectedTotals`**
  - **Given**: главница `1200`, текуща лихва `0%`, срок `12`, платени `0`, наказателна лихва `0%`, нова лихва `0%`, такси `0`, без капитализация
  - **When**: `RefinanceUtils.Calculate(vm)`
  - **Then**:
    - `HasResult = true`, `RemainingMonths = 12`
    - `CurrentMonthlyPayment = 100`, `RemainingBalance = 1200`
    - `PenaltyAmount = 0`, `FeesAmount = 0`
    - `NewMonthlyPayment = 100`, `MonthlyDiff = 0`
    - `TotalOldRemaining = 1200`, `TotalNewRemaining = 1200`, `Savings = 0`

- **`Validate_PaidInstallmentsEqualTerm_BadPath_ReturnsRemainingMonthsError`**
  - **Given**: `PaidInstallments == CurrentTermMonths`
  - **When**: `RefinanceValidations.Validate(vm)`
  - **Then**: има поне една грешка, чието `Message` съдържа текста `"Оставащите месеци"`

