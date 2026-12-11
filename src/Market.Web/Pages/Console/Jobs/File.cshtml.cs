using System.Security.Claims;
using Market.Application;
using Market.Infrastructure.Jobs;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Console.Jobs;

/// <summary>
/// Скачивание файла результата операции — вне общего права раздела (<see cref="ConsolePermissions.JobsRetry"/>):
/// каждый тип операции сам называет право, нужное для его результата
/// (<see cref="IJobHandler.RequiredPermissionKey"/> — например, будущий отчёт продаж потребует
/// то же право, что и его синхронный аналог), поэтому здесь только общий вход для сотрудников
/// консоли (<see cref="ConsoleUserOnlyAttribute"/>), а точная проверка — вручную внутри.
/// </summary>
[ConsoleUserOnly]
public class FileModel(
    IBackgroundJobs backgroundJobs, IEnumerable<IJobHandler> handlers, IConsoleAccess consoleAccess,
    IOptions<JobFilesOptions> jobFilesOptions)
    : PageModel
{
    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var job = await backgroundJobs.GetAsync(id, cancellationToken);
        if (job?.ResultFileName is null)
        {
            return NotFound();
        }

        var handler = handlers.FirstOrDefault(h => h.Type == job.Type);
        var requiredPermissionKey = handler?.RequiredPermissionKey ?? ConsolePermissions.JobsRetry;
        var hasPermission = await consoleAccess.HasAsync(CurrentUserId, requiredPermissionKey, cancellationToken);
        var isAuthor = job.AuthorUserId == CurrentUserId;
        var isOwner = await consoleAccess.IsOwnerAsync(CurrentUserId, cancellationToken);
        if (!hasPermission || !(isAuthor || isOwner))
        {
            return Forbid();
        }

        var path = Path.Combine(jobFilesOptions.Value.FilesRoot, job.ResultFileName);
        if (!System.IO.File.Exists(path))
        {
            // Срок хранения истёк между показом ссылки и переходом по ней (уборка тем же
            // воркером) — та же строка 404, что и отсутствующая запись.
            return NotFound();
        }

        var contentTypeProvider = new FileExtensionContentTypeProvider();
        if (!contentTypeProvider.TryGetContentType(job.ResultFileName, out var contentType))
        {
            contentType = "application/octet-stream";
        }

        return PhysicalFile(path, contentType, job.ResultFileName);
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
