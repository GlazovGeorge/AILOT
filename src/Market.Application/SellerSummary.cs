using Market.Domain;

namespace Market.Application;

/// <summary>Продавец вместе с числом его активных товаров — для плитки в списке продавцов.</summary>
public sealed record SellerSummary(Seller Seller, int ProductCount);
