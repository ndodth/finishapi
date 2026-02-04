'use client';

import { useState, useEffect } from 'react';
import { useRouter } from 'next/navigation';
import Link from 'next/link';
import { supplierApi } from '@/lib/supplier-api';
import { productApi } from '@/lib/product-api';
import { uomApi } from '@/lib/uom-api';
import type { CreateSupplierDto, CreateSupplierProductDto } from '@/types/supplier';
import type { Product } from '@/types/product';
import type { Uom } from '@/types/uom';

export default function NewSupplierPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [products, setProducts] = useState<Product[]>([]);
  const [uoms, setUoms] = useState<Uom[]>([]);
  const [loadingData, setLoadingData] = useState(true);
  const [formData, setFormData] = useState<CreateSupplierDto>({
    code: '',
    name: '',
    contactPerson: '',
    contactPhone: '',
    contactEmail: '',
    address: '',
    taxId: '',
    paymentTerms: '',
    currency: 'THB',
    notes: '',
    rating: undefined,
    active: true,
    products: [],
  });

  // Load products and UOMs on component mount
  useEffect(() => {
    const loadData = async () => {
      try {
        setLoadingData(true);
        const [productsResponse, uomsResponse] = await Promise.all([
          productApi.getAll(),
          uomApi.getAll(),
        ]);

        if (productsResponse.success && productsResponse.products) {
          setProducts(productsResponse.products);
        }
        if (uomsResponse.success && uomsResponse.uoms) {
          setUoms(uomsResponse.uoms);
        }
      } catch (err) {
        console.error('Failed to load products and UOMs:', err);
        setError('Failed to load products and UOMs');
      } finally {
        setLoadingData(false);
      }
    };

    loadData();
  }, []);

  const handleChange = (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>
  ) => {
    const { name, value, type } = e.target;

    if (type === 'checkbox') {
      const checked = (e.target as HTMLInputElement).checked;
      setFormData((prev) => ({ ...prev, [name]: checked }));
    } else if (name === 'rating') {
      setFormData((prev) => ({
        ...prev,
        [name]: value ? parseFloat(value) : undefined,
      }));
    } else {
      setFormData((prev) => ({ ...prev, [name]: value || undefined }));
    }
  };

  const handleAddProduct = () => {
    const newProduct: CreateSupplierProductDto = {
      productId: '',
      uomId: '',
      supplierProductCode: '',
      supplierProductName: '',
      unitPrice: undefined,
      currency: 'THB',
      minOrderQty: undefined,
      leadTimeDays: undefined,
      isPreferred: false,
      active: true,
      effectiveFrom: new Date().toISOString().split('T')[0],
      notes: '',
    };
    setFormData((prev) => ({
      ...prev,
      products: [...(prev.products || []), newProduct],
    }));
  };

  const handleRemoveProduct = (index: number) => {
    setFormData((prev) => ({
      ...prev,
      products: prev.products?.filter((_, i) => i !== index),
    }));
  };

  const handleProductChange = (
    index: number,
    field: keyof CreateSupplierProductDto,
    value: any
  ) => {
    setFormData((prev) => {
      const newProducts = [...(prev.products || [])];
      newProducts[index] = {
        ...newProducts[index],
        [field]: value,
      };
      return { ...prev, products: newProducts };
    });
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError(null);

    try {
      // Clean up products - only include products with required fields filled
      const cleanedProducts = formData.products
        ?.filter((p) => p.productId && p.uomId)
        .map((p) => ({
          ...p,
          // Remove supplierId as it will be set by backend
          supplierId: undefined,
          // Ensure effectiveFrom has a value
          effectiveFrom: p.effectiveFrom || new Date().toISOString().split('T')[0],
        }));

      const dataToSubmit = {
        ...formData,
        products: cleanedProducts && cleanedProducts.length > 0 ? cleanedProducts : undefined,
      };

      const response = await supplierApi.create(dataToSubmit);

      if (response.success && response.supplier) {
        const productCount = cleanedProducts?.length || 0;
        const successMessage = productCount > 0
          ? `Supplier created successfully with ${productCount} product(s)!`
          : 'Supplier created successfully!';
        alert(successMessage);
        router.push('/suppliers');
      } else {
        setError(response.message || 'Failed to create supplier');
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen p-8">
      <div className="max-w-3xl mx-auto">
        {/* Header */}
        <div className="mb-6">
          <Link href="/suppliers" className="text-blue-600 hover:text-blue-800 mb-2 inline-block">
            ← Back to Suppliers
          </Link>
          <h1 className="text-3xl font-bold">New Supplier</h1>
        </div>

        {/* Error */}
        {error && (
          <div className="bg-red-100 border border-red-400 text-red-700 px-4 py-3 rounded mb-4">
            {error}
          </div>
        )}

        {/* Form */}
        <form onSubmit={handleSubmit} className="bg-white shadow rounded-lg p-6">
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            {/* Code */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Code <span className="text-red-500">*</span>
              </label>
              <input
                type="text"
                name="code"
                value={formData.code}
                onChange={handleChange}
                required
                maxLength={64}
                className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              />
            </div>

            {/* Name */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Name <span className="text-red-500">*</span>
              </label>
              <input
                type="text"
                name="name"
                value={formData.name}
                onChange={handleChange}
                required
                maxLength={256}
                className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              />
            </div>

            {/* Contact Person */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Contact Person
              </label>
              <input
                type="text"
                name="contactPerson"
                value={formData.contactPerson || ''}
                onChange={handleChange}
                maxLength={256}
                className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              />
            </div>

            {/* Contact Phone */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Contact Phone
              </label>
              <input
                type="text"
                name="contactPhone"
                value={formData.contactPhone || ''}
                onChange={handleChange}
                maxLength={64}
                className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              />
            </div>

            {/* Contact Email */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Contact Email
              </label>
              <input
                type="email"
                name="contactEmail"
                value={formData.contactEmail || ''}
                onChange={handleChange}
                maxLength={256}
                className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              />
            </div>

            {/* Tax ID */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Tax ID
              </label>
              <input
                type="text"
                name="taxId"
                value={formData.taxId || ''}
                onChange={handleChange}
                maxLength={64}
                className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              />
            </div>

            {/* Payment Terms */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Payment Terms
              </label>
              <input
                type="text"
                name="paymentTerms"
                value={formData.paymentTerms || ''}
                onChange={handleChange}
                maxLength={64}
                placeholder="e.g., NET30, COD"
                className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              />
            </div>

            {/* Currency */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Currency
              </label>
              <select
                name="currency"
                value={formData.currency}
                onChange={handleChange}
                className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              >
                <option value="THB">THB</option>
                <option value="USD">USD</option>
                <option value="EUR">EUR</option>
              </select>
            </div>

            {/* Rating */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Rating (0.00 - 5.00)
              </label>
              <input
                type="number"
                name="rating"
                value={formData.rating || ''}
                onChange={handleChange}
                min="0"
                max="5"
                step="0.01"
                className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              />
            </div>

            {/* Active */}
            <div className="flex items-center">
              <label className="flex items-center cursor-pointer">
                <input
                  type="checkbox"
                  name="active"
                  checked={formData.active}
                  onChange={handleChange}
                  className="mr-2 h-4 w-4"
                />
                <span className="text-sm font-medium text-gray-700">Active</span>
              </label>
            </div>
          </div>

          {/* Address */}
          <div className="mt-6">
            <label className="block text-sm font-medium text-gray-700 mb-2">
              Address
            </label>
            <textarea
              name="address"
              value={formData.address || ''}
              onChange={handleChange}
              rows={3}
              className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
            />
          </div>

          {/* Notes */}
          <div className="mt-6">
            <label className="block text-sm font-medium text-gray-700 mb-2">
              Notes
            </label>
            <textarea
              name="notes"
              value={formData.notes || ''}
              onChange={handleChange}
              rows={3}
              className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
            />
          </div>

          {/* Supplier Products */}
          <div className="mt-8 border-t pt-6">
            <div className="flex justify-between items-center mb-4">
              <h2 className="text-xl font-semibold text-gray-800">Supplier Products</h2>
              <button
                type="button"
                onClick={handleAddProduct}
                disabled={loadingData}
                className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700 text-sm disabled:bg-gray-400 disabled:cursor-not-allowed"
              >
                {loadingData ? 'Loading...' : '+ Add Product'}
              </button>
            </div>

            {loadingData && (
              <div className="text-center py-4 text-gray-500">
                Loading products and UOMs...
              </div>
            )}

            {formData.products && formData.products.length > 0 ? (
              <div className="space-y-6">
                {formData.products.map((product, index) => (
                  <div key={index} className="border rounded-lg p-4 bg-gray-50">
                    <div className="flex justify-between items-center mb-4">
                      <h3 className="font-medium text-gray-700">Product #{index + 1}</h3>
                      <button
                        type="button"
                        onClick={() => handleRemoveProduct(index)}
                        className="text-red-600 hover:text-red-800 text-sm"
                      >
                        Remove
                      </button>
                    </div>

                    <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                      {/* Product */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          Product <span className="text-red-500">*</span>
                        </label>
                        <select
                          value={product.productId}
                          onChange={(e) =>
                            handleProductChange(index, 'productId', e.target.value)
                          }
                          required
                          disabled={loadingData}
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:bg-gray-100 disabled:cursor-not-allowed"
                        >
                          <option value="">-- Select Product --</option>
                          {products.map((p) => (
                            <option key={p.id} value={p.id}>
                              {p.code} - {p.name}
                            </option>
                          ))}
                        </select>
                      </div>

                      {/* UOM */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          UOM <span className="text-red-500">*</span>
                        </label>
                        <select
                          value={product.uomId}
                          onChange={(e) =>
                            handleProductChange(index, 'uomId', e.target.value)
                          }
                          required
                          disabled={loadingData}
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:bg-gray-100 disabled:cursor-not-allowed"
                        >
                          <option value="">-- Select UOM --</option>
                          {uoms.map((u) => (
                            <option key={u.id} value={u.id}>
                              {u.code} - {u.name}
                            </option>
                          ))}
                        </select>
                      </div>

                      {/* Supplier Product Code */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          Supplier Product Code
                        </label>
                        <input
                          type="text"
                          value={product.supplierProductCode || ''}
                          onChange={(e) =>
                            handleProductChange(index, 'supplierProductCode', e.target.value)
                          }
                          maxLength={64}
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
                        />
                      </div>

                      {/* Supplier Product Name */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          Supplier Product Name
                        </label>
                        <input
                          type="text"
                          value={product.supplierProductName || ''}
                          onChange={(e) =>
                            handleProductChange(index, 'supplierProductName', e.target.value)
                          }
                          maxLength={256}
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
                        />
                      </div>

                      {/* Unit Price */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          Unit Price
                        </label>
                        <input
                          type="number"
                          value={product.unitPrice || ''}
                          onChange={(e) =>
                            handleProductChange(
                              index,
                              'unitPrice',
                              e.target.value ? parseFloat(e.target.value) : undefined
                            )
                          }
                          step="0.01"
                          min="0"
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
                        />
                      </div>

                      {/* Currency */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          Currency
                        </label>
                        <select
                          value={product.currency || 'THB'}
                          onChange={(e) =>
                            handleProductChange(index, 'currency', e.target.value)
                          }
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
                        >
                          <option value="THB">THB</option>
                          <option value="USD">USD</option>
                          <option value="EUR">EUR</option>
                        </select>
                      </div>

                      {/* Min Order Qty */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          Min Order Quantity
                        </label>
                        <input
                          type="number"
                          value={product.minOrderQty || ''}
                          onChange={(e) =>
                            handleProductChange(
                              index,
                              'minOrderQty',
                              e.target.value ? parseFloat(e.target.value) : undefined
                            )
                          }
                          step="0.001"
                          min="0"
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
                        />
                      </div>

                      {/* Lead Time Days */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          Lead Time (Days)
                        </label>
                        <input
                          type="number"
                          value={product.leadTimeDays || ''}
                          onChange={(e) =>
                            handleProductChange(
                              index,
                              'leadTimeDays',
                              e.target.value ? parseInt(e.target.value) : undefined
                            )
                          }
                          min="0"
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
                        />
                      </div>

                      {/* Effective From */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          Effective From
                        </label>
                        <input
                          type="date"
                          value={product.effectiveFrom || ''}
                          onChange={(e) =>
                            handleProductChange(index, 'effectiveFrom', e.target.value)
                          }
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
                        />
                      </div>

                      {/* Effective To */}
                      <div>
                        <label className="block text-sm font-medium text-gray-700 mb-1">
                          Effective To
                        </label>
                        <input
                          type="date"
                          value={product.effectiveTo || ''}
                          onChange={(e) =>
                            handleProductChange(index, 'effectiveTo', e.target.value || undefined)
                          }
                          className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
                        />
                      </div>

                      {/* Is Preferred */}
                      <div className="flex items-center">
                        <label className="flex items-center cursor-pointer">
                          <input
                            type="checkbox"
                            checked={product.isPreferred || false}
                            onChange={(e) =>
                              handleProductChange(index, 'isPreferred', e.target.checked)
                            }
                            className="mr-2 h-4 w-4"
                          />
                          <span className="text-sm font-medium text-gray-700">
                            Is Preferred
                          </span>
                        </label>
                      </div>

                      {/* Active */}
                      <div className="flex items-center">
                        <label className="flex items-center cursor-pointer">
                          <input
                            type="checkbox"
                            checked={product.active !== undefined ? product.active : true}
                            onChange={(e) =>
                              handleProductChange(index, 'active', e.target.checked)
                            }
                            className="mr-2 h-4 w-4"
                          />
                          <span className="text-sm font-medium text-gray-700">Active</span>
                        </label>
                      </div>
                    </div>

                    {/* Product Notes */}
                    <div className="mt-4">
                      <label className="block text-sm font-medium text-gray-700 mb-1">
                        Notes
                      </label>
                      <textarea
                        value={product.notes || ''}
                        onChange={(e) =>
                          handleProductChange(index, 'notes', e.target.value)
                        }
                        rows={2}
                        className="w-full px-3 py-2 border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
                      />
                    </div>
                  </div>
                ))}
              </div>
            ) : (
              <p className="text-gray-500 text-center py-4">
                No products added yet. Click &quot;Add Product&quot; to add products to this supplier.
              </p>
            )}
          </div>

          {/* Buttons */}
          <div className="mt-6 flex gap-4">
            <button
              type="submit"
              disabled={loading}
              className="bg-blue-600 text-white px-6 py-2 rounded hover:bg-blue-700 disabled:opacity-50 disabled:cursor-not-allowed"
            >
              {loading ? 'Creating...' : 'Create Supplier'}
            </button>
            <Link
              href="/suppliers"
              className="bg-gray-300 text-gray-700 px-6 py-2 rounded hover:bg-gray-400"
            >
              Cancel
            </Link>
          </div>
        </form>
      </div>
    </div>
  );
}
