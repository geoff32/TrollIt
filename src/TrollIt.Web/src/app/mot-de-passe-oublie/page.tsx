import Link from "next/link";
import AuthForm from "@/components/auth-form";

export default function ForgotPasswordPage() {
  return (
    <main className="auth-layout">
      <section className="auth-aside">
        <Link className="brand" href="/">
          <img className="brand-icon" src="/icon.svg" alt="" width={34} height={34} />
          <span>Troll<span className="brand-light">It</span></span>
        </Link>
        <div className="aside-copy">
          <span className="eyebrow">ACCÈS AU COMPTE</span>
          <h1>Retrouver sa piste.</h1>
          <p>Vérifiez votre identité avec les informations restreintes de votre troll, puis choisissez un nouveau mot de passe TrollIt.</p>
        </div>
        <div className="aside-footer"><span className="status-dot" /> Vos accès restent privés</div>
      </section>
      <section className="auth-main">
        <div className="auth-card">
          <span className="eyebrow">MOT DE PASSE OUBLIÉ</span>
          <h2>Réinitialiser l’accès</h2>
          <p className="muted">Saisissez le numéro de votre troll et son mot de passe restreint MountyHall pour définir un nouveau mot de passe TrollIt.</p>
          <AuthForm mode="reset" />
          <p className="auth-switch"><Link href="/connexion">Retour à la connexion</Link></p>
          <p className="legal-note">TrollIt est un outil communautaire indépendant, non affilié à MountyHall.</p>
        </div>
      </section>
    </main>
  );
}
