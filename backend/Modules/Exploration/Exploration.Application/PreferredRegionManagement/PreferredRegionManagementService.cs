using Exploration.Application.Regions;
using Exploration.Domain.Locations;
using Exploration.Domain.Regions;
using Shared.Domain.Exceptions;

namespace Exploration.Application.PreferredRegionManagement;

public sealed class PreferredRegionManagementService
{
    private readonly IPreferredRegionsRepository _regionsRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PreferredRegionManagementService(IPreferredRegionsRepository regionsRepository, IUnitOfWork unitOfWork)
    {
        _regionsRepository = regionsRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task AddRegionAsync(Guid touristId, PreferredRegionDataDto dto)
    {
        var regions = await _regionsRepository.GetByTouristIdAsync(touristId);
        if (regions is null)
        {
            regions = new PreferredRegions(touristId);
            _regionsRepository.Add(regions);
        }

        regions.AddRegion(dto.Name, CreateArea(dto));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangeRegionAsync(Guid touristId, Guid regionId, PreferredRegionDataDto dto)
    {
        var regions = await GetRegionsAsync(touristId, regionId);

        regions.ChangeRegion(regionId, dto.Name, CreateArea(dto));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteRegionAsync(Guid touristId, Guid regionId)
    {
        var regions = await GetRegionsAsync(touristId, regionId);

        regions.RemoveRegion(regionId);
        await _unitOfWork.SaveChangesAsync();
    }

    // A tourist who never made a region has no aggregate, so the region they ask for cannot be theirs.
    private async Task<PreferredRegions> GetRegionsAsync(Guid touristId, Guid regionId)
    {
        var regions = await _regionsRepository.GetByTouristIdAsync(touristId);
        if (regions is null)
        {
            throw new NotFoundException($"Region {regionId} does not exist.");
        }
        return regions;
    }

    private static RegionArea CreateArea(PreferredRegionDataDto dto)
    {
        return new RegionArea(new Location(dto.Latitude, dto.Longitude), dto.RadiusKm);
    }
}
