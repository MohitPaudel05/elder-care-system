import type { ReactNode } from 'react'
import { Brand } from '@/components/Brand'

export function AccountLayout({ title, description, children }: {
  title: string; description: string; children: ReactNode
}) {
  return (
    <main className="grid min-h-svh bg-white lg:grid-cols-2">
      <div className="flex flex-col px-6 py-8 sm:px-12">
        <div className="mx-auto my-auto w-full max-w-md">
          <Brand />
          <h1 className="mt-9 text-3xl font-bold tracking-tight sm:text-4xl">{title}</h1>
          <p className="mt-3 mb-7 text-muted-foreground">{description}</p>
          {children}
        </div>
      </div>
      <aside className="relative m-5 ml-0 hidden overflow-hidden rounded-[2rem] bg-secondary lg:block">
        <img src="/home-visit.jpg" alt="" className="absolute size-full object-cover" />
        <div className="absolute inset-x-0 bottom-0 bg-gradient-to-t from-teal-950/90 to-transparent p-12 pt-40 text-white">
          <p className="max-w-md text-4xl leading-tight font-bold tracking-tight">Stay close to your parents’ care.</p>
        </div>
      </aside>
    </main>
  )
}
