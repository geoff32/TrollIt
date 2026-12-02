import type { Metadata } from "next";
import InteractiveHelp from "@/components/interactive-help";
import "./globals.css";

export const metadata: Metadata = {
  title: "TrollIt — Le regard tactique",
  description: "Préparez vos prochains tours dans les Terres de MountyHall.",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="fr">
      <body>
        {children}
        <InteractiveHelp />
      </body>
    </html>
  );
}
