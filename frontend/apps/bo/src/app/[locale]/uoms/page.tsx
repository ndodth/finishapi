'use client';

import { useState, useEffect } from 'react';
import Link from 'next/link';
import { uomApi } from '@/lib/uom-api';
import type { Uom } from '@/types/uom';
import { ProtectedRoute } from '@/components/ProtectedRoute';
import { AppLayout } from '@/components/AppLayout';
import { useTheme } from '@/contexts/ThemeContext';

function UomsContent() {
  const { themeConfig } = useTheme();
  const [uoms, setUoms] = useState<Uom[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [searchTerm, setSearchTerm] = useState('');
  const [filteredUoms, setFilteredUoms] = useState<Uom[]>([]);

  useEffect(() => {
    fetchUoms();
  }, []);

  useEffect(() => {
    if (searchTerm) {
      const filtered = uoms.filter(
        (uom) =>
          uom.code.toLowerCase().includes(searchTerm.toLowerCase()) ||
          uom.name.toLowerCase().includes(searchTerm.toLowerCase())
      );
      setFilteredUoms(filtered);
    } else {
      setFilteredUoms(uoms);
    }
  }, [searchTerm, uoms]);

  const fetchUoms = async () => {
    try {
      setLoading(true);
      setError(null);
      const response = await uomApi.getAll();

      if (response.success && response.uoms) {
        setUoms(response.uoms);
        setFilteredUoms(response.uoms);
      } else {
        setError('Failed to fetch UOMs');
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
    } finally {
      setLoading(false);
    }
  };

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault();
  };

  const handleDelete = async (id: string, name: string) => {
    if (!confirm(`Are you sure you want to delete UOM "${name}"?`)) {
      return;
    }

    try {
      const response = await uomApi.delete(id);
      if (response.success) {
        alert('UOM deleted successfully');
        fetchUoms();
      } else {
        alert(response.message || 'Failed to delete UOM');
      }
    } catch (err) {
      alert(err instanceof Error ? err.message : 'An error occurred');
    }
  };

  return (
    <div className="p-8">
      <div className="max-w-7xl mx-auto">
        {/* Header */}
        <div className="flex justify-between items-center mb-6">
          <h1 className="text-3xl font-bold">Units of Measure (UOMs)</h1>
          <Link
            href="/uoms/new"
            className="text-white px-4 py-2 rounded-lg transition shadow-md font-semibold"
            style={{
              background: `linear-gradient(to right, ${themeConfig.colors.gradientStart}, ${themeConfig.colors.gradientEnd})`,
            }}
          >
            + New UOM
          </Link>
        </div>

        {/* Search */}
        <form onSubmit={handleSearch} className="mb-6">
          <div className="flex gap-2">
            <input
              type="text"
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              placeholder="Search UOMs by code or name..."
              className="flex-1 px-4 py-2 border rounded"
            />
            <button
              type="submit"
              className="bg-gray-600 text-white px-6 py-2 rounded hover:bg-gray-700"
            >
              Search
            </button>
          </div>
        </form>

        {/* Error */}
        {error && (
          <div className="bg-red-100 border border-red-400 text-red-700 px-4 py-3 rounded mb-4">
            {error}
          </div>
        )}

        {/* Loading */}
        {loading && (
          <div className="text-center py-8">
            <p className="text-gray-600">Loading UOMs...</p>
          </div>
        )}

        {/* Table */}
        {!loading && !error && (
          <>
            <div className="bg-white shadow rounded-lg overflow-hidden">
              <table className="min-w-full divide-y divide-gray-200">
                <thead className="bg-gray-50">
                  <tr>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Code
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Name
                    </th>
                    <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase">
                      Created At
                    </th>
                    <th className="px-6 py-3 text-right text-xs font-medium text-gray-500 uppercase">
                      Actions
                    </th>
                  </tr>
                </thead>
                <tbody className="bg-white divide-y divide-gray-200">
                  {filteredUoms.length === 0 ? (
                    <tr>
                      <td colSpan={4} className="px-6 py-4 text-center text-gray-500">
                        No UOMs found
                      </td>
                    </tr>
                  ) : (
                    filteredUoms.map((uom) => (
                      <tr key={uom.id} className="hover:bg-gray-50">
                        <td className="px-6 py-4 whitespace-nowrap text-sm font-medium">
                          {uom.code}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-sm">
                          {uom.name}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-sm">
                          {new Date(uom.createdAt).toLocaleString()}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap text-right text-sm font-medium">
                          <Link
                            href={`/uoms/${uom.id}`}
                            className="text-blue-600 hover:text-blue-900 mr-4"
                          >
                            View
                          </Link>
                          <Link
                            href={`/uoms/${uom.id}/edit`}
                            className="text-green-600 hover:text-green-900 mr-4"
                          >
                            Edit
                          </Link>
                          <button
                            onClick={() => handleDelete(uom.id, uom.name)}
                            className="text-red-600 hover:text-red-900"
                          >
                            Delete
                          </button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>

            {/* Stats */}
            <div className="mt-4">
              <p className="text-sm text-gray-700">
                Showing {filteredUoms.length} of {uoms.length} UOMs
              </p>
            </div>
          </>
        )}
      </div>
    </div>
  );
}

export default function UomsPage() {
  return (
    <ProtectedRoute>
      <AppLayout>
        <UomsContent />
      </AppLayout>
    </ProtectedRoute>
  );
}
