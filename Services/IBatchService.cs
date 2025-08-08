using posapp.Dtos;

namespace posapp.Services;


public interface IBatchService
{
    Task<BatchResponse> CreateBatchAsync();
    Task<BatchResponse> AddItemAsync(long batchId, BatchAddItemDto item);
    Task<BatchResponse> UpdateStatusAsync(long batchId, BatchUpsertDto dto); // handles "created", "add", "paid", "cancelled"
    Task<BatchResponse> GetAsync(long batchId);
    Task<IEnumerable<BatchResponse>> GetAllAsync(DateTime? date = null);
    Task<BatchResponse?> GetLatestCreatedAsync();
}
