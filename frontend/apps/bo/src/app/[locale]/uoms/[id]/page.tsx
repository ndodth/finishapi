'use client';

import { useState, useEffect } from 'react';
import { useParams, useRouter } from 'next/navigation';
import Link from 'next/link';
import { uomApi } from '@/lib/uom-api';
import type { Uom } from '@/types/uom';
import { ProtectedRoute } from '@/components/ProtectedRoute';
import { AppLayout } from '@/components/AppLayout';

function UomDetailContent() {
  const params = useParams();
  const router = useRouter();
  const id = params.id as string;

  const [uom, setUom] = useState<Uom | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    fetchUom();
  }, [id]);

  const fetchUom = async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await uomApi.getById(id);

      if (response.success && response.uom) {
        setUom(response.uom);
      } else {
        setError(response.message || 'UOM not found');
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setLoading(false);
    }
  };

  const handleDelete = async () => {
    if (!uom) return;

    if (!confirm(`Are you sure you want to delete UOM "${uom.name}"?`)) {
      return;
    }

    try {
      const response = await uomApi.delete(id);
      if (response.success) {
        alert('UOM deleted successfully');
        router.push('/uoms');
      } else {
        alert(response.message || 'Failed to delete UOM');
      }
    } catch (err) {
      alert(err instanceof Error ? err.message : 'An error occurred');
    }
  };

  if (loading) {
    return (
      <div className="p-8">
        <div className="max-w-5xl mx-auto">
          <p className="text-center text-gray-600">Loading UOM...</p>
        </div>
      </div>
    );
  }

  if (error || !uom) {
    return (
      <div className="p-8">
        <div className="max-w-5xl mx-auto">
          <div className="bg-red-100 border border-red-400 text-red-700 px-4 py-3 rounded mb-4">
            {error || 'UOM not found'}
          </div>
          <Link href="/uoms" className="text-blue-600 hover:text-blue-800">
            ← Back to UOMs
          </Link>
        </div>
      </div>
    );
  }

  return (
    <div className="p-8">
      <div className="max-w-5xl mx-auto">
        {/* Header */}
        <div className="mb-6">
          <nav className="text-sm text-gray-600 mb-2">
            <Link href="/uoms" className="hover:text-gray-900">
              UOMs
            </Link>
            <span className="mx-2">/</span>
            <span>{uom.code}</span>
          </nav>
          <div className="flex justify-between items-start">
            <div>
              <h1 className="text-3xl font-bold">{uom.name}</h1>
              <p className="text-gray-600 mt-1">UOM Code: {uom.code}</p>
            </div>
            <div className="flex gap-2">
              <Link
                href={`/uoms/${id}/edit`}
                className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700"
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

        {/* UOM Details */}
        <div className="bg-white shadow rounded-lg p-6 space-y-6">
          <div>
            <h2 className="text-xl font-semibold mb-4">UOM Information</h2>
            <dl className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div>
                <dt className="text-sm font-medium text-gray-500">UOM Code</dt>
                <dd className="mt-1 text-sm text-gray-900">{uom.code}</dd>
              </div>
              <div>
                <dt className="text-sm font-medium text-gray-500">UOM Name</dt>
                <dd className="mt-1 text-sm text-gray-900">{uom.name}</dd>
              </div>
              <div>
                <dt className="text-sm font-medium text-gray-500">Created At</dt>
                <dd className="mt-1 text-sm text-gray-900">
                  {new Date(uom.createdAt).toLocaleString()}
                </dd>
              </div>
              {uom.updatedAt && (
                <div>
                  <dt className="text-sm font-medium text-gray-500">Updated At</dt>
                  <dd className="mt-1 text-sm text-gray-900">
                    {new Date(uom.updatedAt).toLocaleString()}
                  </dd>
                </div>
              )}
            </dl>
          </div>
        </div>

        {/* Actions */}
        <div className="mt-6 flex gap-4">
          <Link
            href="/uoms"
            className="bg-gray-600 text-white px-4 py-2 rounded hover:bg-gray-700"
          >
            Back to List
          </Link>
        </div>
      </div>
    </div>
  );
}

export default function UomDetailPage() {
  return (
    <ProtectedRoute>
      <AppLayout>
        <UomDetailContent />
      </AppLayout>
    </ProtectedRoute>
  );
}
