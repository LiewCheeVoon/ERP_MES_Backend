using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.MasterCards.Models;

namespace ErpMes.Application.Erp.MasterCards;

public interface IMasterCardService
{
    Task<PagedResult<MasterCardListItemDto>> GetMasterCardsAsync(
        int customerId,
        MasterCardListRequest request,
        CancellationToken cancellationToken = default
    );

    Task<MasterCardDto> GetMasterCardAsync(int id, CancellationToken cancellationToken = default);

    Task<MasterCardRevisionDto> GetRevisionAsync(
        int masterCardId,
        int version,
        CancellationToken cancellationToken = default
    );

    Task<MasterCardDto> CreateMasterCardAsync(
        int customerId,
        CreateMasterCardRequest request,
        CancellationToken cancellationToken = default
    );

    Task<MasterCardDto> UpdateMasterCardAsync(
        int id,
        UpdateMasterCardRequest request,
        CancellationToken cancellationToken = default
    );

    Task<MasterCardRevisionDto> CreateRevisionAsync(
        int id,
        CancellationToken cancellationToken = default
    );

    Task DeleteMasterCardAsync(int id, CancellationToken cancellationToken = default);

    Task<MasterCardLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default);

    Task<BoxTypeDto> AddBoxTypeAsync(
        AddBoxTypeRequest request,
        CancellationToken cancellationToken = default
    );

    Task<UomDto> AddUomAsync(AddUomRequest request, CancellationToken cancellationToken = default);

    Task<BoxTypeDto> GetBoxTypeAsync(int id, CancellationToken cancellationToken = default);

    Task<UomDto> GetUomAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MasterCardPriceDto>> GetPricesAsync(
        int masterCardId,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<MasterCardPriceDto>> UpdatePricesAsync(
        int masterCardId,
        UpdatePricesRequest request,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<MasterCardPriceHistoryDto>> GetPriceHistoryAsync(
        int masterCardId,
        CancellationToken cancellationToken = default
    );

    Task<MasterCardArtworkDto> GetArtworkAsync(
        int masterCardId,
        int version,
        CancellationToken cancellationToken = default
    );

    Task<MasterCardRevisionDto> SetArtworkAsync(
        int masterCardId,
        int version,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default
    );

    Task<MasterCardExportDto> ExportAsync(
        int masterCardId,
        int version,
        CancellationToken cancellationToken = default
    );
}
