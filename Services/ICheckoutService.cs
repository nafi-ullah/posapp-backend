using posapp.Dtos;

namespace posapp.Services;

public interface ICheckoutService
{
    Task<CheckoutResponse> CheckoutAsync(CheckoutRequest request);
}
