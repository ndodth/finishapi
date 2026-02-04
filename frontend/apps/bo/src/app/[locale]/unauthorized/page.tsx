'use client';

import Link from 'next/link';

export default function UnauthorizedPage() {
  return (
    <div className="min-h-screen flex items-center justify-center bg-gradient-to-br from-pink-50 via-white to-green-50">
      <div className="text-center p-8">
        <div className="inline-block p-6 bg-gradient-to-br from-red-400 to-orange-400 rounded-2xl mb-6">
          <svg
            className="w-20 h-20 text-white"
            fill="none"
            stroke="currentColor"
            viewBox="0 0 24 24"
          >
            <path
              strokeLinecap="round"
              strokeLinejoin="round"
              strokeWidth={2}
              d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z"
            />
          </svg>
        </div>

        <h1 className="text-4xl font-bold text-gray-800 mb-4">
          Access Denied
        </h1>
        <p className="text-gray-600 mb-8 max-w-md">
          You don't have permission to access this page. Please contact your administrator if you believe this is a mistake.
        </p>

        <div className="flex gap-4 justify-center">
          <Link
            href="/"
            className="bg-gradient-to-r from-pink-400 to-green-400 text-white px-6 py-3 rounded-lg hover:from-pink-500 hover:to-green-500 transition shadow-md font-semibold"
          >
            Go to Home
          </Link>
          <Link
            href="/login"
            className="bg-white text-gray-700 border border-gray-300 px-6 py-3 rounded-lg hover:bg-gray-50 transition shadow-md font-semibold"
          >
            Login Again
          </Link>
        </div>
      </div>
    </div>
  );
}
