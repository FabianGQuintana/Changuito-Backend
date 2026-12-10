using ChanguitoApp.Application.DTOs.Address;

namespace ChanguitoApp.Application.Interfaces.Services
{
    public interface IAddressService
    {
        Task<AddressResponseDto> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<List<AddressResponseDto>> GetAllAsync(CancellationToken ct = default);
        Task<AddressResponseDto> CreateAsync(CreateAddressDto dto, CancellationToken ct = default);
        Task<AddressResponseDto> UpdateAsync(Guid id, UpdateAddressDto dto, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
