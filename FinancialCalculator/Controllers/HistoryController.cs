using System.Security.Claims;
using FinancialCalculator.Models.History;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialCalculator.Interfaces.IRepository;

namespace FinancialCalculator.Controllers
{
    [Authorize]
    public class HistoryController : Controller
    {
        private readonly IHistoryService _history;

        
        /// Създава нов HistoryController.
        /// Получава history service чрез DI; контролерът остава „тънък“ и делегира данните/заявките към услугата.
        
        public HistoryController(IHistoryService history)
        {
            _history = history;
        }

        
        /// Показва списък с записи от историята на текущия потребител.
        /// Извлича user id на автентикирания потребител, делегира заявката към IHistoryService
        /// и връща view с най-новите записи.
        
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var items = await _history.GetListAsync(userId, take: 200);

            return View(items);
        }

        /// Показва детайли за единичен запис от историята, включително форматиран (pretty) JSON вход/изход.
        /// Зарежда записа само ако принадлежи на текущия потребител. Връща 404 ако липсва.
        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var vm = await _history.GetDetailsAsync(userId, id);
            if (vm is null)
                return NotFound();

            return View(vm);
        }

        /// Пренасочва потребителя към подходящия калкулатор, използвайки избрания запис от историята като източник на входни данни.
        /// Делегира търсенето и решението за маршрутизация към history service; връща 404 ако записът не съществува за потребителя.
        [HttpGet]
        public async Task<IActionResult> Use(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var target = await _history.GetUseTargetAsync(userId, id);
            if (!target.Found)
                return NotFound();

            if (string.IsNullOrWhiteSpace(target.Action) || string.IsNullOrWhiteSpace(target.Controller))
                return RedirectToAction(nameof(Index));

            return RedirectToAction(target.Action, target.Controller, target.RouteValues);
        }

        /// Създава нов preset от даден запис в историята за текущия потребител.
        /// Валидира подаденото име, копира входния JSON от записа в историята в нов preset,
        /// и при успех пренасочва към списъка с preset-и. При неуспешна валидация записва грешка в TempData
        /// и пренасочва обратно към страницата с детайли на историята.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePreset(Guid id, string name)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var result = await _history.SavePresetAsync(userId, id, name);
            return result.Status switch
            {
                SavePresetStatus.InvalidName => HandleInvalidPresetName(id, result.ErrorMessage),
                SavePresetStatus.NotFound => NotFound(),
                _ => RedirectToAction("Index", "Presets")
            };
        }

        /// Сравнява няколко записа от историята (от един и същ калкулатор), като „сплесква“ JSON вход/изход до редове.
        /// Налага минимум 2 и максимум 5 записа, проверява всички да са от един и същ вид калкулатор,
        /// и връща view model с подравнени редове ключ/стойности за сравнение „един до друг“.
        [HttpGet]
        public async Task<IActionResult> Compare([FromQuery] Guid[] ids)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var vm = await _history.CompareAsync(userId, ids);
            return View(vm);
        }

        /// Експортира историята на потребителя (или избрани записи) като CSV файл в UTF-8
        /// Ако са подадени ids, експортира само тези записи; иначе експортира до 200 от най-новите.
        /// Връща file response за сваляне с име на файл, съдържащо timestamp.
        [HttpGet]
        public async Task<IActionResult> ExportCsv([FromQuery] Guid[]? ids)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var export = await _history.ExportCsvAsync(userId, ids);
            return File(export.Bytes, export.ContentType, export.FileName);
        }

        /// Изтрива запис от историята, който принадлежи на текущия потребител.
        /// Делегира към history service, за да се гарантира собствеността, да се изтрие редът и да се запишат промените.
        /// При успех пренасочва обратно към списъка с историята.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var deleted = await _history.DeleteAsync(userId, id);
            if (!deleted)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        /// Записва съобщение за валидация на името на preset-а в TempData и пренасочва обратно към детайлния изглед.
        /// Това запазва POST/Redirect/GET потока, като същевременно показва грешка за валидация на потребителя.
        private IActionResult HandleInvalidPresetName(Guid id, string? errorMessage)
        {
            TempData["PresetError"] = string.IsNullOrWhiteSpace(errorMessage)
                ? "Моля въведете име за preset-а."
                : errorMessage;

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}

