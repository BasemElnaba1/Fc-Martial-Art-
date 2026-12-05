using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Enums;

namespace FCStore.Infrastructure.Services;

public sealed class PaymentGatewayFactory(IEnumerable<IPaymentGatewayService> gateways) : IPaymentGatewayFactory
{
    public IPaymentGatewayService GetProvider(PaymentMethod method) => method switch
    {
        PaymentMethod.PaymobCard => GetProvider("Paymob"),
        PaymentMethod.KashierCard => GetProvider("Kashier"),
        _ => throw new NotSupportedException($"Payment method {method} does not use an online card gateway.")
    };

    public IPaymentGatewayService GetProvider(string providerName)
    {
        return gateways.FirstOrDefault(g => string.Equals(g.ProviderName, providerName, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotSupportedException($"Payment gateway '{providerName}' is not registered.");
    }
}
