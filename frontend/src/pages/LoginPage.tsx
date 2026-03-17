export function LoginPage() {
  return (
    <div className="min-h-screen flex items-center justify-center bg-gray-900">
      <div className="bg-gray-800 p-8 rounded-lg shadow-lg w-96 space-y-4">
        <h1 className="text-2xl font-bold text-white text-center">HeistLog</h1>
        <p className="text-gray-400 text-center text-sm">
          Sign in to continue
        </p>
        {/* These are plain <a> tags — not React Router <Link> — because they
            trigger a full-page navigation to the backend OAuth challenge endpoint */}
        <a
          href="/api/auth/login/google"
          className="flex items-center justify-center w-full py-2 px-4 bg-white text-gray-900 rounded hover:bg-gray-100 font-medium"
        >
          Continue with Google
        </a>
        <a
          href="/api/auth/login/discord"
          className="flex items-center justify-center w-full py-2 px-4 bg-indigo-600 text-white rounded hover:bg-indigo-700 font-medium"
        >
          Continue with Discord
        </a>
      </div>
    </div>
  )
}
