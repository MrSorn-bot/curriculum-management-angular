using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.MajorMaster;
namespace CurriculumandCourse_System.Services.Interfaces;
public interface IMajorMasterService { Task<PagedResult<MajorMasterDto>> GetAllAsync(MajorMasterQueryParams query, CancellationToken ct = default); Task<MajorMasterDto?> GetByIdAsync(int id, CancellationToken ct = default); Task<MajorMasterDto> CreateAsync(SaveMajorMasterDto dto, CancellationToken ct = default); Task<MajorMasterDto?> UpdateAsync(int id, SaveMajorMasterDto dto, CancellationToken ct = default); Task<bool> DeleteAsync(int id, CancellationToken ct = default); }
