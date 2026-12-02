using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryManagement.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ErpExpansion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "SupplierPayments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProductSeatsJson",
                table: "SubscriptionPlans",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "StockTransfers",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "StockTransfers",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "StockTransfers",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "StockTransfers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "StockTransfers",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "StockTransfers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "StockTransferItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "StockTransferItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "StockTransferItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "StockTransferItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "StockTransferItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "StockTransferItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "StockTransferItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "StockTransferItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "StockTransferItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "StockTransferItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "StockEntryItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "StockEntryItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "StockEntryItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "StockEntryItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "StockEntryItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "StockEntryItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "StockEntryItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "StockEntryItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "StockEntryItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "StockEntryItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "StockEntries",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "StockEntries",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "StockEntries",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "StockEntries",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "StockEntries",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "StockEntries",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "StockEntries",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "StockEntries",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "StockAudits",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "StockAudits",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "StockAudits",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "StockAudits",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "StockAudits",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "StockAudits",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "StockAudits",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "StockAudits",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "StockAuditItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "StockAuditItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "StockAuditItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "StockAuditItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "StockAuditItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "StockAuditItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "StockAuditItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "StockAuditItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "StockAuditItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "StockAuditItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "StockAdjustments",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "StockAdjustments",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "StockAdjustments",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "StockAdjustments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "StockAdjustments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "StockAdjustments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "StockAdjustments",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "StockAdjustments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "StockAdjustmentItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "StockAdjustmentItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "StockAdjustmentItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "StockAdjustmentItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "StockAdjustmentItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "StockAdjustmentItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "StockAdjustmentItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "StockAdjustmentItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "StockAdjustmentItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "StockAdjustmentItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "SalesReturns",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "SalesReturns",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "SalesReturns",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "SalesReturns",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "SalesReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "SalesReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "SalesReturns",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "SalesReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "SalesReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "SalesReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "SalesReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "SalesReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "SalesReturnItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "SalesReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "SalesReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "SalesReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "SalesReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "SalesReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "SalesQuotations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "SalesQuotations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "SalesQuotations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "SalesQuotations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "SalesQuotations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "SalesQuotations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "SalesQuotations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "SalesQuotations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "SalesQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "SalesQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "SalesQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "SalesQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "SalesQuotationItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "SalesQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "SalesQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "SalesQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "SalesQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "SalesQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "SalesOrders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "SalesOrders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "SalesOrders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "SalesOrders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "SalesOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "SalesOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "SalesOrders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "SalesOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "SalesOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "SalesOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "SalesOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "SalesOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "SalesOrderItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "SalesOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "SalesOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "SalesOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "SalesOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "SalesOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "SalesInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "SalesInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "SalesInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "SalesInvoices",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "SalesInvoices",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "SalesInvoices",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "SalesInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "SalesInvoices",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "SalesInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "SalesInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "SalesInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "SalesInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "SalesInvoiceItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "SalesInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "SalesInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "SalesInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "SalesInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "SalesInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "PurchaseReturns",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "PurchaseReturns",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "PurchaseReturns",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "PurchaseReturns",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "PurchaseReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "PurchaseReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "PurchaseReturns",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "PurchaseReturns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "PurchaseReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "PurchaseReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "PurchaseReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "PurchaseReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "PurchaseReturnItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "PurchaseReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "PurchaseReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "PurchaseReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "PurchaseReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "PurchaseReturnItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "PurchaseRequisitions",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "PurchaseRequisitions",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "PurchaseRequisitions",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "PurchaseRequisitions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "PurchaseRequisitions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "PurchaseRequisitions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "PurchaseRequisitions",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "PurchaseRequisitions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "PurchaseRequisitionItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "PurchaseRequisitionItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "PurchaseRequisitionItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "PurchaseRequisitionItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "PurchaseRequisitionItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "PurchaseRequisitionItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "PurchaseRequisitionItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "PurchaseRequisitionItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "PurchaseRequisitionItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "PurchaseRequisitionItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "PurchaseQuotations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "PurchaseQuotations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "PurchaseQuotations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "PurchaseQuotations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "PurchaseQuotations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "PurchaseQuotations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "PurchaseQuotations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "PurchaseQuotations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "PurchaseQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "PurchaseQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "PurchaseQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "PurchaseQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "PurchaseQuotationItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "PurchaseQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "PurchaseQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "PurchaseQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "PurchaseQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "PurchaseQuotationItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "PurchaseOrders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "PurchaseOrders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "PurchaseOrders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "PurchaseOrders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "PurchaseOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "PurchaseOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "PurchaseOrders",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "PurchaseOrders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "PurchaseOrderItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "PurchaseOrderItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "PurchaseInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "PurchaseInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "PurchaseInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "PurchaseInvoices",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "PurchaseInvoices",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "PurchaseInvoices",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "PurchaseInvoices",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "PurchaseInvoices",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "PurchaseInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "PurchaseInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "PurchaseInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "PurchaseInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "PurchaseInvoiceItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "PurchaseInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "PurchaseInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "PurchaseInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "PurchaseInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "PurchaseInvoiceItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "Products",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ProductSeatsJson",
                table: "OrganisationSubscriptions",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProductSeatsJson",
                table: "LicenceKeys",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "GoodsReceipts",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "GoodsReceipts",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "GoodsReceipts",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "GoodsReceipts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "GoodsReceipts",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "GoodsReceipts",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "GoodsReceipts",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "GoodsReceipts",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "GoodsReceiptItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "GoodsReceiptItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "GoodsReceiptItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "GoodsReceiptItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "GoodsReceiptItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "GoodsReceiptItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "GoodsReceiptItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "GoodsReceiptItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "GoodsReceiptItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "GoodsReceiptItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessTotal",
                table: "DeliveryChallans",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstTotal",
                table: "DeliveryChallans",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstTotal",
                table: "DeliveryChallans",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsInterState",
                table: "DeliveryChallans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PartyGstin",
                table: "DeliveryChallans",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlaceOfSupplyCode",
                table: "DeliveryChallans",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstTotal",
                table: "DeliveryChallans",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "SupplierStateCode",
                table: "DeliveryChallans",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CessAmount",
                table: "DeliveryChallanItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CessRate",
                table: "DeliveryChallanItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstAmount",
                table: "DeliveryChallanItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CgstRate",
                table: "DeliveryChallanItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HsnCode",
                table: "DeliveryChallanItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstAmount",
                table: "DeliveryChallanItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IgstRate",
                table: "DeliveryChallanItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstAmount",
                table: "DeliveryChallanItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SgstRate",
                table: "DeliveryChallanItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxableValue",
                table: "DeliveryChallanItems",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "CustomerPayments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    AccountType = table.Column<string>(type: "text", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsGroup = table.Column<bool>(type: "boolean", nullable: false),
                    IsSystem = table.Column<bool>(type: "boolean", nullable: false),
                    SystemCode = table.Column<string>(type: "text", nullable: true),
                    OpeningBalance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    IsBank = table.Column<bool>(type: "boolean", nullable: false),
                    IsCash = table.Column<bool>(type: "boolean", nullable: false),
                    BankName = table.Column<string>(type: "text", nullable: true),
                    BankAccountNo = table.Column<string>(type: "text", nullable: true),
                    Ifsc = table.Column<string>(type: "text", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Accounts_Accounts_ParentId",
                        column: x => x.ParentId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Accounts_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttendanceDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CheckIn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CheckOut = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    WorkHours = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    IsPaidLeave = table.Column<bool>(type: "boolean", nullable: false),
                    Remarks = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_EmployeeProfiles_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "EmployeeProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttendanceRecords_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CrmActivities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityType = table.Column<string>(type: "text", nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityType = table.Column<string>(type: "text", nullable: false),
                    Subject = table.Column<string>(type: "text", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    ActivityDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Outcome = table.Column<string>(type: "text", nullable: true),
                    NextFollowUpAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDone = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrmActivities_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EInvoiceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<string>(type: "text", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentNumber = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Irn = table.Column<string>(type: "text", nullable: true),
                    AckNo = table.Column<string>(type: "text", nullable: true),
                    AckDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SignedQrCode = table.Column<string>(type: "text", nullable: true),
                    SignedInvoice = table.Column<string>(type: "text", nullable: true),
                    RequestJson = table.Column<string>(type: "text", nullable: true),
                    ResponseJson = table.Column<string>(type: "text", nullable: true),
                    Error = table.Column<string>(type: "text", nullable: true),
                    CancelReason = table.Column<string>(type: "text", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Source = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EInvoiceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EInvoiceRecords_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EwayBills",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<string>(type: "text", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentNumber = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    EwbNo = table.Column<string>(type: "text", nullable: true),
                    EwbDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ValidUpto = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SupplyType = table.Column<string>(type: "text", nullable: false),
                    SubSupplyType = table.Column<string>(type: "text", nullable: false),
                    DistanceKm = table.Column<int>(type: "integer", nullable: false),
                    TransMode = table.Column<string>(type: "text", nullable: false),
                    TransporterId = table.Column<string>(type: "text", nullable: true),
                    TransporterName = table.Column<string>(type: "text", nullable: true),
                    TransDocNo = table.Column<string>(type: "text", nullable: true),
                    TransDocDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VehicleNo = table.Column<string>(type: "text", nullable: true),
                    VehicleType = table.Column<string>(type: "text", nullable: false),
                    TotalValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    RequestJson = table.Column<string>(type: "text", nullable: true),
                    ResponseJson = table.Column<string>(type: "text", nullable: true),
                    Error = table.Column<string>(type: "text", nullable: true),
                    CancelReason = table.Column<string>(type: "text", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Source = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EwayBills", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EwayBills_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LockDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AutoPostDocuments = table.Column<bool>(type: "boolean", nullable: false),
                    DefaultBankAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    DefaultCashAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FinanceSettings_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GstComplianceSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Mode = table.Column<string>(type: "text", nullable: false),
                    GspBaseUrl = table.Column<string>(type: "text", nullable: true),
                    ClientId = table.Column<string>(type: "text", nullable: true),
                    ClientSecretEncrypted = table.Column<string>(type: "text", nullable: true),
                    ApiUsername = table.Column<string>(type: "text", nullable: true),
                    ApiPasswordEncrypted = table.Column<string>(type: "text", nullable: true),
                    EInvoiceEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    EwayBillEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    EwayBillThreshold = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LastTestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastTestMessage = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GstComplianceSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GstComplianceSettings_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Holidaies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HolidayDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    IsOptional = table.Column<bool>(type: "boolean", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Holidaies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Holidaies_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JournalEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "text", nullable: false),
                    EntryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    VoucherType = table.Column<string>(type: "text", nullable: false),
                    Narration = table.Column<string>(type: "text", nullable: true),
                    SourceType = table.Column<string>(type: "text", nullable: true),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceNumber = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    ReversalOfId = table.Column<Guid>(type: "uuid", nullable: true),
                    TotalDebit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalCredit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PostingKey = table.Column<string>(type: "text", nullable: true),
                    IsAutomatic = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JournalEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JournalEntries_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Leads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CompanyName = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    Mobile = table.Column<string>(type: "text", nullable: true),
                    Source = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExpectedValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Requirement = table.Column<string>(type: "text", nullable: true),
                    Address = table.Column<string>(type: "text", nullable: true),
                    City = table.Column<string>(type: "text", nullable: true),
                    State = table.Column<string>(type: "text", nullable: true),
                    NextFollowUpAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LostReason = table.Column<string>(type: "text", nullable: true),
                    ConvertedCustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConvertedOpportunityId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Leads_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LeaveTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    AnnualQuota = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    IsPaid = table.Column<bool>(type: "boolean", nullable: false),
                    CarryForward = table.Column<bool>(type: "boolean", nullable: false),
                    MaxCarryForward = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveTypes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LeaveTypes_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayrollRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    TotalGross = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalDeductions = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalNet = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalEmployerContribution = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    JournalEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    PaymentJournalId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayrollRuns_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalaryStructures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Basic = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Hra = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SpecialAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PfApplicable = table.Column<bool>(type: "boolean", nullable: false),
                    EsiApplicable = table.Column<bool>(type: "boolean", nullable: false),
                    ProfessionalTax = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TdsMonthly = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherDeduction = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    BankAccountNo = table.Column<string>(type: "text", nullable: true),
                    Ifsc = table.Column<string>(type: "text", nullable: true),
                    Pan = table.Column<string>(type: "text", nullable: true),
                    Uan = table.Column<string>(type: "text", nullable: true),
                    EsiNumber = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalaryStructures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SalaryStructures_EmployeeProfiles_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "EmployeeProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalaryStructures_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SubcontractOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "text", nullable: false),
                    OrderDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    BillOfMaterialId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlannedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReceivedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ServiceRate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobWorkerWarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    DueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    MaterialCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ServiceCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PurchaseInvoiceId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubcontractOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubcontractOrders_BillOfMaterials_BillOfMaterialId",
                        column: x => x.BillOfMaterialId,
                        principalTable: "BillOfMaterials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubcontractOrders_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubcontractOrders_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubcontractOrders_Suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubcontractOrders_Warehouses_JobWorkerWarehouseId",
                        column: x => x.JobWorkerWarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubcontractOrders_Warehouses_WarehouseId",
                        column: x => x.WarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserLicenceSeats",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductCode = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserLicenceSeats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserLicenceSeats_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserLicenceSeats_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkCenters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CostPerHour = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CapacityHoursPerDay = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkCenters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkCenters_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JournalLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Debit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Credit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PartyType = table.Column<string>(type: "text", nullable: true),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: true),
                    Narration = table.Column<string>(type: "text", nullable: true),
                    ClearedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BankReference = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JournalLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JournalLines_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JournalLines_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JournalLines_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Opportunities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    LeadId = table.Column<Guid>(type: "uuid", nullable: true),
                    Stage = table.Column<string>(type: "text", nullable: false),
                    Probability = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ExpectedValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ExpectedCloseDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    SalesQuotationId = table.Column<Guid>(type: "uuid", nullable: true),
                    SalesOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    LostReason = table.Column<string>(type: "text", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Opportunities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Opportunities_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Opportunities_Leads_LeadId",
                        column: x => x.LeadId,
                        principalTable: "Leads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Opportunities_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LeaveApplications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "text", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaveTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ToDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HalfDay = table.Column<bool>(type: "boolean", nullable: false),
                    Days = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    DecidedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DecisionComment = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LeaveApplications_EmployeeProfiles_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "EmployeeProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeaveApplications_LeaveTypes_LeaveTypeId",
                        column: x => x.LeaveTypeId,
                        principalTable: "LeaveTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeaveApplications_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Payslips",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PayrollRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    MonthDays = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PaidDays = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LopDays = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Basic = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Hra = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SpecialAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Gross = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PfEmployee = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PfEmployer = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    EsiEmployee = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    EsiEmployer = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ProfessionalTax = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Tds = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherDeduction = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalDeductions = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    NetPay = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payslips", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Payslips_EmployeeProfiles_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "EmployeeProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Payslips_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Payslips_PayrollRuns_PayrollRunId",
                        column: x => x.PayrollRunId,
                        principalTable: "PayrollRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SubcontractMaterials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubcontractOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuantityPerUnit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    RequiredQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SentQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ConsumedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReturnedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubcontractMaterials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubcontractMaterials_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubcontractMaterials_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubcontractMaterials_SubcontractOrders_SubcontractOrderId",
                        column: x => x.SubcontractOrderId,
                        principalTable: "SubcontractOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SubcontractMovements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubcontractOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<string>(type: "text", nullable: false),
                    MovementType = table.Column<string>(type: "text", nullable: false),
                    MovementDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LinesJson = table.Column<string>(type: "text", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    VehicleNo = table.Column<string>(type: "text", nullable: true),
                    Remarks = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubcontractMovements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubcontractMovements_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubcontractMovements_SubcontractOrders_SubcontractOrderId",
                        column: x => x.SubcontractOrderId,
                        principalTable: "SubcontractOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BomOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BillOfMaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    SetupMinutes = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    RunMinutesPerUnit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BomOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BomOperations_BillOfMaterials_BillOfMaterialId",
                        column: x => x.BillOfMaterialId,
                        principalTable: "BillOfMaterials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BomOperations_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BomOperations_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    WorkCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    PlannedMinutes = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ActualMinutes = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CompletedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Operator = table.Column<string>(type: "text", nullable: true),
                    Cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionOperations_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOperations_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductionOperations_WorkCenters_WorkCenterId",
                        column: x => x.WorkCenterId,
                        principalTable: "WorkCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayments_AccountId",
                table: "SupplierPayments",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerPayments_AccountId",
                table: "CustomerPayments",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_OrganisationId",
                table: "Accounts",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_OrganisationId_Code",
                table: "Accounts",
                columns: new[] { "OrganisationId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_OrganisationId_SystemCode",
                table: "Accounts",
                columns: new[] { "OrganisationId", "SystemCode" });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_ParentId",
                table: "Accounts",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_EmployeeId_AttendanceDate",
                table: "AttendanceRecords",
                columns: new[] { "EmployeeId", "AttendanceDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_OrganisationId",
                table: "AttendanceRecords",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_BomOperations_BillOfMaterialId",
                table: "BomOperations",
                column: "BillOfMaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_BomOperations_OrganisationId",
                table: "BomOperations",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_BomOperations_WorkCenterId",
                table: "BomOperations",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivities_EntityType_EntityId",
                table: "CrmActivities",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmActivities_OrganisationId",
                table: "CrmActivities",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_EInvoiceRecords_Irn",
                table: "EInvoiceRecords",
                column: "Irn");

            migrationBuilder.CreateIndex(
                name: "IX_EInvoiceRecords_OrganisationId",
                table: "EInvoiceRecords",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_EInvoiceRecords_OrganisationId_DocumentType_DocumentId",
                table: "EInvoiceRecords",
                columns: new[] { "OrganisationId", "DocumentType", "DocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_EwayBills_EwbNo",
                table: "EwayBills",
                column: "EwbNo");

            migrationBuilder.CreateIndex(
                name: "IX_EwayBills_OrganisationId",
                table: "EwayBills",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_EwayBills_OrganisationId_DocumentType_DocumentId",
                table: "EwayBills",
                columns: new[] { "OrganisationId", "DocumentType", "DocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceSettings_OrganisationId",
                table: "FinanceSettings",
                column: "OrganisationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GstComplianceSettings_OrganisationId",
                table: "GstComplianceSettings",
                column: "OrganisationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Holidaies_OrganisationId",
                table: "Holidaies",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_Holidaies_OrganisationId_HolidayDate",
                table: "Holidaies",
                columns: new[] { "OrganisationId", "HolidayDate" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntries_OrganisationId",
                table: "JournalEntries",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntries_OrganisationId_EntryDate",
                table: "JournalEntries",
                columns: new[] { "OrganisationId", "EntryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntries_OrganisationId_Number",
                table: "JournalEntries",
                columns: new[] { "OrganisationId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntries_OrganisationId_PostingKey",
                table: "JournalEntries",
                columns: new[] { "OrganisationId", "PostingKey" },
                unique: true,
                filter: "\"PostingKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_JournalEntries_SourceType_SourceId",
                table: "JournalEntries",
                columns: new[] { "SourceType", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalLines_AccountId",
                table: "JournalLines",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_JournalLines_JournalEntryId",
                table: "JournalLines",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_JournalLines_OrganisationId",
                table: "JournalLines",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_JournalLines_OrganisationId_AccountId",
                table: "JournalLines",
                columns: new[] { "OrganisationId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_JournalLines_PartyType_PartyId",
                table: "JournalLines",
                columns: new[] { "PartyType", "PartyId" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_OrganisationId",
                table: "Leads",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_OrganisationId_Number",
                table: "Leads",
                columns: new[] { "OrganisationId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_OrganisationId_Status",
                table: "Leads",
                columns: new[] { "OrganisationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveApplications_EmployeeId",
                table: "LeaveApplications",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveApplications_LeaveTypeId",
                table: "LeaveApplications",
                column: "LeaveTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveApplications_OrganisationId",
                table: "LeaveApplications",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveApplications_OrganisationId_Number",
                table: "LeaveApplications",
                columns: new[] { "OrganisationId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveTypes_OrganisationId",
                table: "LeaveTypes",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveTypes_OrganisationId_Code",
                table: "LeaveTypes",
                columns: new[] { "OrganisationId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_CustomerId",
                table: "Opportunities",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_LeadId",
                table: "Opportunities",
                column: "LeadId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_OrganisationId",
                table: "Opportunities",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_OrganisationId_Number",
                table: "Opportunities",
                columns: new[] { "OrganisationId", "Number" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_OrganisationId",
                table: "PayrollRuns",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollRuns_OrganisationId_Year_Month",
                table: "PayrollRuns",
                columns: new[] { "OrganisationId", "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payslips_EmployeeId",
                table: "Payslips",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Payslips_OrganisationId",
                table: "Payslips",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_Payslips_PayrollRunId",
                table: "Payslips",
                column: "PayrollRunId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOperations_OrganisationId",
                table: "ProductionOperations",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOperations_ProductionOrderId",
                table: "ProductionOperations",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOperations_WorkCenterId",
                table: "ProductionOperations",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryStructures_EmployeeId",
                table: "SalaryStructures",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryStructures_OrganisationId",
                table: "SalaryStructures",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractMaterials_OrganisationId",
                table: "SubcontractMaterials",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractMaterials_ProductId",
                table: "SubcontractMaterials",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractMaterials_SubcontractOrderId",
                table: "SubcontractMaterials",
                column: "SubcontractOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractMovements_OrganisationId",
                table: "SubcontractMovements",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractMovements_OrganisationId_Number",
                table: "SubcontractMovements",
                columns: new[] { "OrganisationId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractMovements_SubcontractOrderId",
                table: "SubcontractMovements",
                column: "SubcontractOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractOrders_BillOfMaterialId",
                table: "SubcontractOrders",
                column: "BillOfMaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractOrders_JobWorkerWarehouseId",
                table: "SubcontractOrders",
                column: "JobWorkerWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractOrders_OrganisationId",
                table: "SubcontractOrders",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractOrders_OrganisationId_Number",
                table: "SubcontractOrders",
                columns: new[] { "OrganisationId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractOrders_ProductId",
                table: "SubcontractOrders",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractOrders_SupplierId",
                table: "SubcontractOrders",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_SubcontractOrders_WarehouseId",
                table: "SubcontractOrders",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_UserLicenceSeats_OrganisationId",
                table: "UserLicenceSeats",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_UserLicenceSeats_UserId_ProductCode",
                table: "UserLicenceSeats",
                columns: new[] { "UserId", "ProductCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkCenters_OrganisationId",
                table: "WorkCenters",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCenters_OrganisationId_Code",
                table: "WorkCenters",
                columns: new[] { "OrganisationId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerPayments_Accounts_AccountId",
                table: "CustomerPayments",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierPayments_Accounts_AccountId",
                table: "SupplierPayments",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CustomerPayments_Accounts_AccountId",
                table: "CustomerPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupplierPayments_Accounts_AccountId",
                table: "SupplierPayments");

            migrationBuilder.DropTable(
                name: "AttendanceRecords");

            migrationBuilder.DropTable(
                name: "BomOperations");

            migrationBuilder.DropTable(
                name: "CrmActivities");

            migrationBuilder.DropTable(
                name: "EInvoiceRecords");

            migrationBuilder.DropTable(
                name: "EwayBills");

            migrationBuilder.DropTable(
                name: "FinanceSettings");

            migrationBuilder.DropTable(
                name: "GstComplianceSettings");

            migrationBuilder.DropTable(
                name: "Holidaies");

            migrationBuilder.DropTable(
                name: "JournalLines");

            migrationBuilder.DropTable(
                name: "LeaveApplications");

            migrationBuilder.DropTable(
                name: "Opportunities");

            migrationBuilder.DropTable(
                name: "Payslips");

            migrationBuilder.DropTable(
                name: "ProductionOperations");

            migrationBuilder.DropTable(
                name: "SalaryStructures");

            migrationBuilder.DropTable(
                name: "SubcontractMaterials");

            migrationBuilder.DropTable(
                name: "SubcontractMovements");

            migrationBuilder.DropTable(
                name: "UserLicenceSeats");

            migrationBuilder.DropTable(
                name: "Accounts");

            migrationBuilder.DropTable(
                name: "JournalEntries");

            migrationBuilder.DropTable(
                name: "LeaveTypes");

            migrationBuilder.DropTable(
                name: "Leads");

            migrationBuilder.DropTable(
                name: "PayrollRuns");

            migrationBuilder.DropTable(
                name: "WorkCenters");

            migrationBuilder.DropTable(
                name: "SubcontractOrders");

            migrationBuilder.DropIndex(
                name: "IX_SupplierPayments_AccountId",
                table: "SupplierPayments");

            migrationBuilder.DropIndex(
                name: "IX_CustomerPayments_AccountId",
                table: "CustomerPayments");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "ProductSeatsJson",
                table: "SubscriptionPlans");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "StockTransfers");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "StockTransferItems");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "StockEntryItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "StockEntries");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "StockEntries");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "StockEntries");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "StockEntries");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "StockEntries");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "StockEntries");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "StockEntries");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "StockEntries");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "StockAudits");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "StockAudits");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "StockAudits");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "StockAudits");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "StockAudits");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "StockAudits");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "StockAudits");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "StockAudits");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "StockAuditItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "StockAdjustments");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "StockAdjustments");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "StockAdjustments");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "StockAdjustments");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "StockAdjustments");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "StockAdjustments");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "StockAdjustments");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "StockAdjustments");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "StockAdjustmentItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "SalesReturns");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "SalesReturnItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "SalesQuotations");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "SalesQuotations");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "SalesQuotations");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "SalesQuotations");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "SalesQuotations");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "SalesQuotations");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "SalesQuotations");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "SalesQuotations");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "SalesQuotationItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "SalesOrderItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "PurchaseReturns");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "PurchaseReturns");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "PurchaseReturns");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "PurchaseReturns");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "PurchaseReturns");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "PurchaseReturns");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "PurchaseReturns");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "PurchaseReturns");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "PurchaseReturnItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "PurchaseRequisitions");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "PurchaseRequisitions");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "PurchaseRequisitions");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "PurchaseRequisitions");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "PurchaseRequisitions");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "PurchaseRequisitions");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "PurchaseRequisitions");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "PurchaseRequisitions");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "PurchaseRequisitionItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "PurchaseQuotations");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "PurchaseQuotations");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "PurchaseQuotations");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "PurchaseQuotations");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "PurchaseQuotations");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "PurchaseQuotations");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "PurchaseQuotations");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "PurchaseQuotations");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "PurchaseQuotationItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ProductSeatsJson",
                table: "OrganisationSubscriptions");

            migrationBuilder.DropColumn(
                name: "ProductSeatsJson",
                table: "LicenceKeys");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "GoodsReceipts");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "GoodsReceipts");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "GoodsReceipts");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "GoodsReceipts");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "GoodsReceipts");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "GoodsReceipts");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "GoodsReceipts");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "GoodsReceipts");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "GoodsReceiptItems");

            migrationBuilder.DropColumn(
                name: "CessTotal",
                table: "DeliveryChallans");

            migrationBuilder.DropColumn(
                name: "CgstTotal",
                table: "DeliveryChallans");

            migrationBuilder.DropColumn(
                name: "IgstTotal",
                table: "DeliveryChallans");

            migrationBuilder.DropColumn(
                name: "IsInterState",
                table: "DeliveryChallans");

            migrationBuilder.DropColumn(
                name: "PartyGstin",
                table: "DeliveryChallans");

            migrationBuilder.DropColumn(
                name: "PlaceOfSupplyCode",
                table: "DeliveryChallans");

            migrationBuilder.DropColumn(
                name: "SgstTotal",
                table: "DeliveryChallans");

            migrationBuilder.DropColumn(
                name: "SupplierStateCode",
                table: "DeliveryChallans");

            migrationBuilder.DropColumn(
                name: "CessAmount",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "CessRate",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "CgstAmount",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "CgstRate",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "HsnCode",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "IgstAmount",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "IgstRate",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "SgstAmount",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "SgstRate",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "TaxableValue",
                table: "DeliveryChallanItems");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "CustomerPayments");
        }
    }
}
