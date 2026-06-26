using FluentValidation;
using WarehouseHub.API.Controllers.v1;
using WarehouseHub.Application.Authentication;

namespace WarehouseHub.API.Validation;

internal static class LineValidationRules
{
    internal static bool NoDuplicateProducts<T>(IEnumerable<T> lines, Func<T, Guid> productIdSelector) =>
        lines.Select(productIdSelector).Distinct().Count() == lines.Count();
}

public sealed class CategoryUpsertRequestValidator : AbstractValidator<CategoryUpsertRequest>
{
    public CategoryUpsertRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class SupplierUpsertRequestValidator : AbstractValidator<SupplierUpsertRequest>
{
    public SupplierUpsertRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ContactPerson).MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(30);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public sealed class WarehouseUpsertRequestValidator : AbstractValidator<WarehouseUpsertRequest>
{
    public WarehouseUpsertRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(200);
    }
}

public sealed class ProductCreateRequestValidator : AbstractValidator<ProductCreateRequest>
{
    public ProductCreateRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(50);
        RuleFor(x => x.CategoryPublicId).NotEmpty().WithMessage("Category is required.");
        RuleFor(x => x.SupplierPublicId).NotEmpty().WithMessage("Supplier is required.");
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ReorderLevel).GreaterThanOrEqualTo(0);
    }
}

public sealed class PermissionUpsertRequestValidator : AbstractValidator<PermissionUpsertRequest>
{
    public PermissionUpsertRequestValidator()
    {
        RuleFor(x => x.Module).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Action).NotEmpty().MaximumLength(50);
    }
}

public sealed class InventoryCreateRequestValidator : AbstractValidator<InventoryCreateRequest>
{
    public InventoryCreateRequestValidator()
    {
        RuleFor(x => x.WarehousePublicId).NotEmpty().WithMessage("Warehouse is required.");
        RuleFor(x => x.ProductPublicId).NotEmpty().WithMessage("Product is required.");
        RuleFor(x => x.QuantityOnHand).GreaterThanOrEqualTo(0);
    }
}

public sealed class InventoryUpdateRequestValidator : AbstractValidator<InventoryUpdateRequest>
{
    public InventoryUpdateRequestValidator()
    {
        RuleFor(x => x.QuantityOnHand).GreaterThanOrEqualTo(0);
    }
}

public sealed class PurchaseOrderLineRequestValidator : AbstractValidator<PurchaseOrderLineRequest>
{
    public PurchaseOrderLineRequestValidator()
    {
        RuleFor(x => x.ProductPublicId).NotEmpty().WithMessage("Product is required.");
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
    }
}

public sealed class PurchaseOrderCreateRequestValidator : AbstractValidator<PurchaseOrderCreateRequest>
{
    public PurchaseOrderCreateRequestValidator()
    {
        RuleFor(x => x.SupplierPublicId).NotEmpty().WithMessage("Supplier is required.");
        RuleFor(x => x.WarehousePublicId).NotEmpty().WithMessage("Warehouse is required.");
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one line item is required.");
        RuleFor(x => x.Lines).Must(lines => LineValidationRules.NoDuplicateProducts(lines, l => l.ProductPublicId))
            .WithMessage("Each product can only appear once per purchase order.");
        RuleForEach(x => x.Lines).SetValidator(new PurchaseOrderLineRequestValidator());
    }
}

public sealed class GoodsReceiptLineRequestValidator : AbstractValidator<GoodsReceiptLineRequest>
{
    public GoodsReceiptLineRequestValidator()
    {
        RuleFor(x => x.ProductPublicId).NotEmpty().WithMessage("Product is required.");
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class GoodsReceiptCreateRequestValidator : AbstractValidator<GoodsReceiptCreateRequest>
{
    public GoodsReceiptCreateRequestValidator()
    {
        RuleFor(x => x.WarehousePublicId).NotEmpty().WithMessage("Warehouse is required.");
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one line item is required.");
        RuleFor(x => x.Lines).Must(lines => LineValidationRules.NoDuplicateProducts(lines, l => l.ProductPublicId))
            .WithMessage("Each product can only appear once per goods receipt.");
        RuleForEach(x => x.Lines).SetValidator(new GoodsReceiptLineRequestValidator());
    }
}

public sealed class StockTransferLineRequestValidator : AbstractValidator<StockTransferLineRequest>
{
    public StockTransferLineRequestValidator()
    {
        RuleFor(x => x.ProductPublicId).NotEmpty().WithMessage("Product is required.");
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class StockTransferCreateRequestValidator : AbstractValidator<StockTransferCreateRequest>
{
    public StockTransferCreateRequestValidator()
    {
        RuleFor(x => x.FromWarehousePublicId).NotEmpty().WithMessage("Source warehouse is required.");
        RuleFor(x => x.ToWarehousePublicId).NotEmpty().WithMessage("Destination warehouse is required.");
        RuleFor(x => x).Must(x => x.FromWarehousePublicId != x.ToWarehousePublicId)
            .WithMessage("Source and destination warehouses must be different.");
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one line item is required.");
        RuleFor(x => x.Lines).Must(lines => LineValidationRules.NoDuplicateProducts(lines, l => l.ProductPublicId))
            .WithMessage("Each product can only appear once per transfer.");
        RuleForEach(x => x.Lines).SetValidator(new StockTransferLineRequestValidator());
    }
}

public sealed class StockAdjustmentLineRequestValidator : AbstractValidator<StockAdjustmentLineRequest>
{
    public StockAdjustmentLineRequestValidator()
    {
        RuleFor(x => x.ProductPublicId).NotEmpty().WithMessage("Product is required.");
        RuleFor(x => x.QuantityChange).NotEqual(0).WithMessage("Quantity change cannot be zero.");
    }
}

public sealed class StockAdjustmentCreateRequestValidator : AbstractValidator<StockAdjustmentCreateRequest>
{
    public StockAdjustmentCreateRequestValidator()
    {
        RuleFor(x => x.WarehousePublicId).NotEmpty().WithMessage("Warehouse is required.");
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one line item is required.");
        RuleFor(x => x.Lines).Must(lines => LineValidationRules.NoDuplicateProducts(lines, l => l.ProductPublicId))
            .WithMessage("Each product can only appear once per adjustment.");
        RuleForEach(x => x.Lines).SetValidator(new StockAdjustmentLineRequestValidator());
    }
}

public sealed class CreateRoleRequestValidator : AbstractValidator<CreateRoleRequest>
{
    public CreateRoleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Description).MaximumLength(200);
    }
}

public sealed class UpdateRoleRequestValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator() => Include(new CreateRoleRequestValidator());
}

public sealed class CloneRoleRequestValidator : AbstractValidator<CloneRoleRequest>
{
    public CloneRoleRequestValidator() => Include(new CreateRoleRequestValidator());
}

public sealed class AssignPermissionRequestValidator : AbstractValidator<AssignPermissionRequest>
{
    public AssignPermissionRequestValidator()
    {
        RuleFor(x => x.PermissionPublicId).NotEmpty().WithMessage("Permission is required.");
    }
}

public sealed class SetRolePermissionsRequestValidator : AbstractValidator<SetRolePermissionsRequest>
{
    public SetRolePermissionsRequestValidator()
    {
        RuleFor(x => x.PermissionPublicIds).NotNull();
    }
}

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.RolePublicIds).NotEmpty().WithMessage("At least one role is required.");
    }
}

public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.RolePublicIds).NotEmpty().WithMessage("At least one role is required.");
    }
}

public sealed class AdminResetPasswordRequestValidator : AbstractValidator<AdminResetPasswordRequest>
{
    public AdminResetPasswordRequestValidator()
    {
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8);
    }
}

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.EmailOrUserName).NotEmpty();
    }
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8);
    }
}

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.FirstName).MaximumLength(50);
        RuleFor(x => x.LastName).MaximumLength(50);
        RuleFor(x => x.Phone).MaximumLength(30);
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8);
    }
}

public sealed class UpdateSettingRequestValidator : AbstractValidator<UpdateSettingRequest>
{
    public UpdateSettingRequestValidator()
    {
        RuleFor(x => x.Value).NotEmpty().MaximumLength(500);
    }
}
