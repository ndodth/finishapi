'use client';

import { useState, useEffect } from 'react';
import { useParams, useRouter } from 'next/navigation';
import Link from 'next/link';
import { supplierApi } from '@/lib/supplier-api';
import type { Supplier, SupplierProduct } from '@/types/supplier';

export default function SupplierDetailPage() {
  const params = useParams();
  const router = useRouter();
  const id = params.id as string;

  const [supplier, setSupplier] = useState<Supplier | null>(null);
  const [products, setProducts] = useState<SupplierProduct[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    fetchSupplier();
  }, [id]);

  const fetchSupplier = async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await supplierApi.getById(id, true);

      if (response.success && response.supplier) {
        setSupplier(response.supplier);
        setProducts(response.products || []);
      } else {
        setError(response.message || 'Supplier not found');
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setLoading(false);
    }
  };

  const handleDelete = async () => {
    if (!supplier) return;

    if (!confirm(`Are you sure you want to delete supplier "${supplier.name}"?`)) {
      return;
    }

    try {
      const response = await supplierApi.delete(id);
      if (response.success) {
        alert('Supplier deleted successfully');
        router.push('/suppliers');
      } else {
        alert(response.message || 'Failed to delete supplier');
      }
    } catch (err) {
      alert(err instanceof Error ? err.message : 'An error occurred');
    }
  };

  if (loading) {
    return (
      <div className="min-h-screen p-8">
        <div className="max-w-5xl mx-auto">
          <p className="text-center text-gray-600">Loading supplier...</p>
        </div>
      </div>
    );
  }

  if (error || !supplier) {
    return (
      <div className="min-h-screen p-8">
        <div className="max-w-5xl mx-auto">
          <div className="bg-red-100 border border-red-400 text-red-700 px-4 py-3 rounded mb-4">
            {error || 'Supplier not found'}
          </div>
          <Link href="/suppliers" className="text-blue-600 hover:text-blue-800">
            ← Back to Suppliers
          </Link>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen p-8">
      <div className="max-w-5xl mx-auto">
        {/* Header */}
        <div className="mb-6">
          <Link href="/suppliers" className="text-blue-600 hover:text-blue-800 mb-2 inline-block">
            ← Back to Suppliers
          </Link>
          <div className="flex justify-between items-center">
            <div>
              <h1 className="text-3xl font-bold">{supplier.name}</h1>
              <p className="text-gray-600">Code: {supplier.code}</p>
            </div>
            <div className="flex gap-2">
              <Link
                href={`/suppliers/${id}/edit`}
                className="bg-blue-600 text-white px-4 py-2 rounded hover:bg-blue-700"
              >
                Edit
              </Link>
              <button
                onClick={handleDelete}
                className="bg-red-600 text-white px-4 py-2 rounded hover:bg-red-700"
              >
                Delete
              </button>
            </div>
          </div>
        </div>

        {/* Supplier Details */}
        <div className="bg-white shadow rounded-lg p-6 mb-6">
          <h2 className="text-xl font-semibold mb-4">Supplier Information</h2>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            <div>
              <p className="text-sm font-medium text-gray-500">Contact Person</p>
              <p className="mt-1">{supplier.contactPerson || '-'}</p>
            </div>
            <div>
              <p className="text-sm font-medium text-gray-500">Contact Phone</p>
              <p className="mt-1">{supplier.contactPhone || '-'}</p>
            </div>
            <div>
              <p className="text-sm font-medium text-gray-500">Contact Email</p>
              <p className="mt-1">{supplier.contactEmail || '-'}</p>
            </div>
            <div>
              <p className="text-sm font-medium text-gray-500">Tax ID</p>
              <p className="mt-1">{supplier.taxId || '-'}</p>
            </div>
            <div>
              <p className="text-sm font-medium text-gray-500">Payment Terms</p>
              <p className="mt-1">{supplier.paymentTerms || '-'}</p>
            </div>
            <div>
              <p className="text-sm font-medium text-gray-500">Currency</p>
              <p className="mt-1">{supplier.currency}</p>
            </div>
            <div>
              <p className="text-sm font-medium text-gray-500">Rating</p>
              <p className="mt-1">
                {supplier.rating ? `${supplier.rating.toFixed(2)} / 5.00` : '-'}
              </p>
            </div>
            <div>
              <p className="text-sm font-medium text-gray-500">Status</p>
              <p className="mt-1">
                <span
                  className={`px-2 py-1 rounded text-xs ${
                    supplier.active
                      ? 'bg-green-100 text-green-800'
                      : 'bg-red-100 text-red-800'
                  }`}
                >
                  {supplier.active ? 'Active' : 'Inactive'}
                </span>
              </p>
            </div>
            <div className="md:col-span-2">
              <p className="text-sm font-medium text-gray-500">Address</p>
              <p className="mt-1 whitespace-pre-wrap">{supplier.address || '-'}</p>
            </div>
            {supplier.notes && (
              <div className="md:col-span-2">
                <p className="text-sm font-medium text-gray-500">Notes</p>
                <p className="mt-1 whitespace-pre-wrap">{supplier.notes}</p>
              </div>
            )}
          </div>
        </div>

        {/* Products */}
        <div className="bg-white shadow rounded-lg p-6">
          <div className="flex justify-between items-center mb-4">
            <h2 className="text-xl font-semibold">Products ({products.length})</h2>
            <Link
              href={`/suppliers/${id}/products/new`}
              className="bg-blue-600 text-white px-4 py-2 rounded hover:bg-blue-700 text-sm"
            >
              + Add Product
            </Link>
          </div>

          {products.length === 0 ? (
            <p className="text-center text-gray-500 py-4">No products associated with this supplier</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="min-w-full divide-y divide-gray-200">
                <thead className="bg-gray-50">
                  <tr>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Product
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      UOM
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Unit Price
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Min Order Qty
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Lead Time
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Preferred
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Status
                    </th>
                  </tr>
                </thead>
                <tbody className="bg-white divide-y divide-gray-200">
                  {products.map((product) => (
                    <tr key={product.id} className="hover:bg-gray-50">
                      <td className="px-6 py-4 whitespace-nowrap text-sm">
                        {product.productName}
                      </td>
                      <td className="px-6 py-4 whitespace-nowrap text-sm">
                        {product.uomName}
                      </td>
                      <td className="px-6 py-4 whitespace-nowrap text-sm">
                        {product.unitPrice
                          ? `${product.unitPrice.toFixed(2)} ${product.currency}`
                          : '-'}
                      </td>
                      <td className="px-6 py-4 whitespace-nowrap text-sm">
                        {product.minOrderQty || '-'}
                      </td>
                      <td className="px-6 py-4 whitespace-nowrap text-sm">
                        {product.leadTimeDays ? `${product.leadTimeDays} days` : '-'}
                      </td>
                      <td className="px-6 py-4 whitespace-nowrap text-sm">
                        {product.isPreferred ? '⭐ Yes' : 'No'}
                      </td>
                      <td className="px-6 py-4 whitespace-nowrap text-sm">
                        <span
                          className={`px-2 py-1 rounded text-xs ${
                            product.active
                              ? 'bg-green-100 text-green-800'
                              : 'bg-red-100 text-red-800'
                          }`}
                        >
                          {product.active ? 'Active' : 'Inactive'}
                        </span>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
