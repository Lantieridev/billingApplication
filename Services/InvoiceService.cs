using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using BillingApplication.Domain.Entities;
using BillingApplication.Services.Interfaces;
using BillingApplication.Data.Interfaces;
using Microsoft.Extensions.Configuration;

namespace BillingApplication.Services
{
    public class InvoiceService : IInvoiceService
    {
        private static readonly decimal[] AllowedVatRates = { 0m, 10.5m, 21m, 27m };

        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IProductRepository _productRepository;  // ← INTERFAZ ESPECÍFICA
        private readonly ICustomerRepository _customerRepository;
        private readonly IPaymentMethodRepository _paymentMethodRepository;
        private readonly decimal _defaultVatRate;

        public InvoiceService(
            IInvoiceRepository invoiceRepository,
            IProductRepository productRepository,
            ICustomerRepository customerRepository,
            IPaymentMethodRepository paymentMethodRepository,
            IConfiguration? configuration = null)
        {
            _invoiceRepository = invoiceRepository;
            _productRepository = productRepository;
            _customerRepository = customerRepository;
            _paymentMethodRepository = paymentMethodRepository;

            var configuredRate = configuration?["Billing:DefaultVatRate"];
            _defaultVatRate = string.IsNullOrWhiteSpace(configuredRate)
                ? 21m
                : decimal.Parse(configuredRate, CultureInfo.InvariantCulture);

            if (!AllowedVatRates.Contains(_defaultVatRate))
                throw new ArgumentException($"Tasa de IVA por defecto no permitida: {_defaultVatRate}. Permitidas: 0, 10.5, 21, 27.");
        }

        public async Task<Invoice> CreateInvoiceAsync(Invoice invoice, List<InvoiceDetail> details)
        {
            if (details == null || details.Count == 0)
            {
                throw new InvalidOperationException("La factura debe tener al menos un detalle.");
            }

            var customer = await _customerRepository.GetByIdAsync(invoice.ClienteId);
            if (customer == null || !customer.Activo)
            {
                throw new InvalidOperationException($"Cliente con ID {invoice.ClienteId} no encontrado o inactivo.");
            }

            var paymentMethod = await _paymentMethodRepository.GetByIdAsync(invoice.FormaPagoId);
            if (paymentMethod == null || !paymentMethod.Activo)
            {
                throw new InvalidOperationException($"Forma de pago con ID {invoice.FormaPagoId} no encontrada o inactiva.");
            }

            // Validar stock para cada producto (acumulando cantidades si el mismo producto aparece en más de un detalle)
            var requestedQuantities = new Dictionary<int, int>();
            foreach (var detail in details)
            {
                if (detail.Cantidad <= 0)
                {
                    throw new InvalidOperationException("La cantidad del producto debe ser mayor a cero.");
                }

                var product = await _productRepository.GetByIdAsync(detail.ProductoId);
                if (product == null)
                {
                    throw new InvalidOperationException($"Producto con ID {detail.ProductoId} no encontrado.");
                }

                requestedQuantities.TryGetValue(detail.ProductoId, out var currentQty);
                var totalRequested = currentQty + detail.Cantidad;
                requestedQuantities[detail.ProductoId] = totalRequested;

                if (product.Stock < totalRequested)
                {
                    throw new InvalidOperationException($"Stock insuficiente. Disponible: {product.Stock}");
                }

                // El precio siempre debe salir del producto persistido, no del payload del
                // llamador -- hoy el único llamador (la consola) ya lo hace bien, pero la
                // regla de negocio debe vivir en el service, no depender de que cada llamador
                // se acuerde de copiarla correctamente.
                detail.PrecioUnidad = product.PrecioUnitario;
            }

            try
            {
                // Generar número de factura
                invoice.NumeroFactura = await _invoiceRepository.GenerateNextInvoiceNumberAsync();

                // Calcular totales
                CalculateInvoiceTotals(invoice, details);

                // Crear factura + detalles + descuento de stock en una única transacción atómica:
                // si algo falla a mitad de camino, se hace rollback completo (no queda stock
                // descontado sin factura registrada, ni factura sin sus detalles).
                invoice.Id = await _invoiceRepository.CreateInvoiceTransactionAsync(invoice, details);

                return await _invoiceRepository.GetInvoiceWithDetailsAsync(invoice.Id);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al crear la factura: {ex.Message}", ex);
            }
        }

        private void CalculateInvoiceTotals(Invoice invoice, List<InvoiceDetail> details)
        {
            invoice.Subtotal = 0m;
            invoice.Impuesto = 0m;
            foreach (var detail in details)
            {
                var rate = detail.TasaIva ?? _defaultVatRate;
                if (!AllowedVatRates.Contains(rate))
                    throw new ArgumentException($"Tasa de IVA no permitida: {rate}. Permitidas: 0, 10.5, 21, 27.");

                detail.TasaIva = rate;
                detail.Subtotal = Math.Round(detail.Cantidad * detail.PrecioUnidad, 2, MidpointRounding.AwayFromZero);
                var lineTax = Math.Round(detail.Subtotal * (rate / 100m), 2, MidpointRounding.AwayFromZero);
                invoice.Subtotal += detail.Subtotal;
                invoice.Impuesto += lineTax;
            }
            invoice.Subtotal = Math.Round(invoice.Subtotal, 2, MidpointRounding.AwayFromZero);
            invoice.Impuesto = Math.Round(invoice.Impuesto, 2, MidpointRounding.AwayFromZero);
            invoice.Total = Math.Round(invoice.Subtotal + invoice.Impuesto, 2, MidpointRounding.AwayFromZero);
        }

        public async Task<Invoice> GetInvoiceByIdAsync(int id)
        {
            return await _invoiceRepository.GetInvoiceWithDetailsAsync(id);
        }

        public async Task<IEnumerable<Invoice>> GetAllInvoicesAsync()
        {
            return await _invoiceRepository.GetAllAsync();
        }

        public async Task<IEnumerable<Invoice>> GetAllInvoicesAsync(string? estado)
        {
            return await _invoiceRepository.GetAllAsync(estado);
        }

        public async Task CancelInvoiceAsync(int id)
        {
            await _invoiceRepository.CancelInvoiceAsync(id);
        }

        public async Task<string> GenerateNextInvoiceNumberAsync()
        {
            return await _invoiceRepository.GenerateNextInvoiceNumberAsync();
        }
    }
}