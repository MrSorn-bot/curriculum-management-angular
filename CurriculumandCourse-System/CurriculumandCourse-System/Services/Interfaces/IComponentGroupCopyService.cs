using CurriculumandCourse_System.Models.DTOs.ComponentGroupCopy;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface IComponentGroupCopyService
{
    Task<StructureCopyPreviewDto> GetPreviewAsync(int targetMajorId, CancellationToken cancellationToken = default);
    Task<CopyStructureResultDto> CopyAsync(CopyStructureRequestDto request, CancellationToken cancellationToken = default);
}
