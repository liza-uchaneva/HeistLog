// frontend/src/pages/LoginPage.tsx
import { useEffect } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { useAuth } from "../hooks/useAuth";

const ERROR_MESSAGES: Record<string, string> = {
  email_required:
    "Your account has no email address. Please use a different provider.",
  oauth_failed: "Sign-in failed. Please try again.",
};

export function LoginPage() {
  const { user, isLoading } = useAuth();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const errorCode = searchParams.get("error");
  const errorMessage = errorCode
    ? (ERROR_MESSAGES[errorCode] ?? "Sign-in failed. Please try again.")
    : null;
  const isJoining = searchParams.get("joining") === "true";

  useEffect(() => {
    if (!isLoading && user) {
      navigate("/dashboard", { replace: true });
    }
  }, [user, isLoading, navigate]);

  if (isLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-[#0d0d0f]">
        <div className="text-[#6b6b7a] text-sm">Loading...</div>
      </div>
    );
  }

  return (
    <div className="min-h-screen flex items-center justify-center bg-[#0d0d0f]">
      <div className="w-full max-w-[280px] flex flex-col items-center gap-3 py-7">
        {/* Wordmark */}
        <div
          className="text-[#c8a96e] text-2xl font-bold tracking-[3px] uppercase"
          style={{ fontFamily: "Georgia, serif" }}
        >
          HeistLog
        </div>
        <div className="text-[#6b6b7a] text-[11px] tracking-[2px] uppercase">
          Blades in the Dark
        </div>

        {/* Divider */}
        <div className="w-full border-t border-[#2a2a35] my-1" />

        {/* Prompt */}
        {!isJoining && (
          <div className="text-[#a0a0b8] text-xs text-center leading-relaxed">
            Sign in to manage your games,
            <br />
            track clocks, and run heists.
          </div>
        )}

        {/* Divider */}
        <div className="w-full border-t border-[#2a2a35] my-0.5" />

        {/* Error */}
        {errorMessage && (
          <div className="w-full text-center text-[11px] text-red-400 bg-red-950/30 border border-red-900/40 rounded px-3 py-2">
            {errorMessage}
          </div>
        )}

        {/* Joining note */}
        {isJoining && (
          <div className="w-full text-center text-[11px] text-[#a0a0b8]">
            Before you join, you need to authorize.
          </div>
        )}

        {/* OAuth buttons */}
        <a
          href="/api/auth/login/google"
          className="w-full text-center bg-[#1a1a24] border border-[#2a2a35] text-[#c8c8d8] py-2.5 rounded text-[13px] hover:bg-[#22222f] transition-colors"
        >
          Continue with Google
        </a>
        <a
          href="/api/auth/login/discord"
          className="w-full text-center bg-[#5865f2] text-white py-2.5 rounded text-[13px] font-medium hover:bg-[#4752c4] transition-colors"
        >
          Continue with Discord
        </a>

        {/* Footer */}
        <div className="text-[#3a3a4a] text-[10px] text-center mt-1">
          No password. No account setup.
        </div>
      </div>
    </div>
  );
}
