using CurriculumandCourse_System.Models.DTOs.ComponentGroupSync;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface IComponentGroupSyncService
{
    Task<SyncComponentGroupPreviewDto> GetPreviewAsync(
        int componentTypeId,
        CancellationToken cancellationToken = default);

    Task<SyncComponentGroupResultDto> SyncAsync(
        SyncComponentGroupRequestDto request,
        CancellationToken cancellationToken = default);

    Task<SyncComponentGroupResultDto> SyncSelectedGroupsAsync(
        SyncSelectedGroupsRequestDto request,
        CancellationToken cancellationToken = default);
}
