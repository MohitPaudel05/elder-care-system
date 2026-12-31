import { Link, Route, Routes } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { Brand } from '@/components/Brand'
import { FoundationPreview } from '@/pages/FoundationPreview'
import { LandingPage } from '@/pages/LandingPage'

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<LandingPage />} />
      <Route path="/preview" element={<FoundationPreview />} />
      <Route path="*" element={
        <main className="mx-auto grid max-w-lg justify-items-center gap-6 px-6 py-24">
          <Brand />
          <h1 className="text-2xl font-bold">Page not found</h1>
          <Button asChild><Link to="/">Back to WeCare</Link></Button>
        </main>
      } />
    </Routes>
  )
}
