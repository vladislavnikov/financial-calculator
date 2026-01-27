using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Models.RefinanceCalculator;
using FinancialCalculator.Services;
using FinancialCalculator.Validation;
using System.Security.Claims;

namespace FinancialCalculator.Controllers
{
    /// <summary>
    /// Контролер, който обработва HTTP заявките,
    /// свързани с калкулатора за рефинансиране.
    /// Отговаря за валидацията на входните данни,
    /// извикването на бизнес логиката и връщането на подходящите изгледи.
    /// </summary>
    public class RefinanceController : Controller
    {
        private readonly RefinanceService _service;

        /// <summary>
        /// Създава нова инстанция на <see cref="RefinanceController"/>.
        /// </summary>
        /// <param name="service">
        /// Сервизен слой, отговорен за бизнес логиката
        /// при рефинансиране и съхранението на данни.
        /// </param>
        public RefinanceController(RefinanceService service)
        {
            _service = service;
        }

        /// <summary>
        /// Показва страницата с калкулатора за рефинансиране.
        /// По желание зарежда предварително запазени данни
        /// от историята на потребителя или от предварително зададен шаблон.
        /// </summary>
        /// <param name="fromHistoryId">
        /// Идентификатор на запазено изчисление от историята на потребителя.
        /// </param>
        /// <param name="fromPresetId">
        /// Идентификатор на предварително запазена конфигурация (preset).
        /// </param>
        /// <returns>
        /// Изглед с формата за рефинансиране,
        /// попълнена с наличните данни при нужда.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> Index(
            Guid? fromHistoryId = null,
            Guid? fromPresetId = null)
        {
            // Ако не е избрана история или preset, връщаме празен модел
            if (fromHistoryId is null && fromPresetId is null)
                return View(new RefinancingViewModel());

            // Проверка дали потребителят е автентикиран,
            // преди да се достъпят запазени данни
            if (!User.Identity!.IsAuthenticated)
                return Challenge();

            // Вземане на уникалния идентификатор на потребителя
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            // Зареждане на данни от история или от preset
            var vm = fromHistoryId is not null
                ? await _service.LoadFromHistoryAsync(userId, fromHistoryId.Value)
                : await _service.LoadFromPresetAsync(userId, fromPresetId!.Value);

            // Връщане на 404, ако заявените данни не съществуват
            return vm is null ? NotFound() : View(vm);
        }

        /// <summary>
        /// Обработва изпращането на формата за рефинансиране.
        /// Извършва валидация, пресмята резултатите
        /// и по желание ги запазва в историята на потребителя.
        /// </summary>
        /// <param name="vm">
        /// ViewModel с входните данни за рефинансиране,
        /// въведени от потребителя.
        /// </param>
        /// <returns>
        /// Изглед с резултатите от изчисленията
        /// или с грешки при валидация.
        /// </returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(RefinancingViewModel vm)
        {
            // Проверка за валидност на модела (Data Annotations)
            if (!ModelState.IsValid)
                return View(vm);

            // Допълнителна бизнес валидация
            var errors = RefinanceValidations.Validate(vm);
            foreach (var (field, message) in errors)
            {
                if (string.IsNullOrWhiteSpace(field))
                    ModelState.AddModelError(string.Empty, message);
                else
                    ModelState.AddModelError(field, message);
            }

            // Ако има валидационни грешки, връщаме формата
            if (!ModelState.IsValid)
                return View(vm);

            // Извършване на изчисленията за рефинансиране
            RefinanceUtils.Calculate(vm);

            // Запазване на резултата в историята,
            // ако потребителят е автентикиран
            if (User.Identity!.IsAuthenticated)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
                await _service.SaveHistoryAsync(userId, vm);
            }

            return View(vm);
        }
    }
}
