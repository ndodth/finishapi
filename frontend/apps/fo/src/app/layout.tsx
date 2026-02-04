import type { Metadata } from 'next'
import './globals.css'

export const metadata: Metadata = {
  title: 'ProcureFresh - Front Office',
  description: 'ProcureFresh procurement management system - Front office',
}

export default function RootLayout({
  children,
}: {
  children: React.ReactNode
}) {
  return (
    <html lang="en">
      <body className="antialiased">{children}</body>
    </html>
  )
}
