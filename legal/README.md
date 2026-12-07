# Legal drafts for Orgodesk

**Drafts, not legal advice, not reviewed by a lawyer.** Rewritten 2026-11-12 from common practice and from what the
app actually does (checked in the code). Whether a lawyer reviews them before release is Rex's call
(HQ/testing/PRODUCTION.md section 8).

| File | Ships where |
|---|---|
| [EULA.md](EULA.md) | In the zip as `EULA.txt` (release.bat copies it) and linked on the Gumroad page. |
| [PRIVACY.md](PRIVACY.md) | On the Gumroad page (or a page it links to). |
| [REFUNDS.md](REFUNDS.md) | On the Gumroad page. From 1.2.0 it says Orgodesk is free and points at the suite bundle's own policy. |

## Blanks for Rex (search for the square brackets)

| Blank | Where | Notes |
|---|---|---|
| Seller name | all three | **Filled 2026-11-12: CRC Solutions** (Rex's decision; a separate software name can come later). If CRC Solutions is not a registered company, the accurate form is "<your name>, doing business as CRC Solutions": change it before release. |
| `[STATE]` | EULA, PRIVACY | **Filled 2026-11-13: New Jersey** (Rex). |
| Support email | all three, README-buyers.txt, Sales.cs | **Filled 2026-11-12: support@crc-solutions.org**, forwarded free to Rex's Gmail by Cloudflare Email Routing (the paid Google Workspace mailbox lapsed in September 2026). **Working 2026-11-12:** MX and SPF point at Cloudflare, routing Enabled, and a test message shows as received and forwarded in Cloudflare's log. The test was sent from the same Gmail it forwards to, and Gmail hides its own returning copy, so before release send one from a different account and see it land in the inbox. Replies go out from the Gmail address unless "Send mail as" is set up. No DMARC record on the domain yet. |
| `[DATE]` | all three | **Filled 2026-11-13: 13 November 2026** (Rex: "today"). Change it if the texts change again before the product page goes live. |
| `[2]` years for support emails | PRIVACY | Change if you keep them longer or shorter. |
| Update emails | PRIVACY ("Your purchase") | **Decided 2026-11-13:** no update emails. Orgodesk shows an in-app notice instead (tray balloon + menu entry, tick box in Settings, on by default). PRIVACY also says Gumroad may email buyers about a serious fix (security or data loss); remove that sentence if you never want to. |
| `[UPDATE HOST]` | PRIVACY (table) | Where the version file lives, once chosen (see SALES.md "Update notice"). Must match `UpdateUrl` in Sales.cs. If the release ships with `UpdateUrl` empty, delete the version-file row and the sentence about it in "The short version". |

## What the drafts are built from

- **EULA:** the clauses standard software EULAs carry (license grant and scope, restrictions, ownership, updates,
  third-party components, warranty disclaimer, limitation of liability, termination, governing law, severability,
  entire agreement), plus a consumer-rights carve-out so the disclaimers don't claim more than consumer law allows.
- **Privacy policy:** the items GDPR Article 13 asks for (who the controller is, what data, why and on what legal
  basis, who receives it, transfers abroad, how long it is kept, the person's rights and the right to complain) and
  California's CalOPPA items (effective date, Do Not Track statement, how changes are announced). The CCPA's extra
  duties apply only above its size thresholds, which a new one-person seller is far below.
- **Refund policy:** Gumroad lets sellers choose between a 30-day money-back guarantee and no refunds at account
  level; 30 days is used here because a no-refund stance doesn't stop chargebacks, and too many chargebacks put the
  Gumroad account at risk. It also covers the Smart App Control case, because Orgodesk ships unsigned for now.

## Facts the drafts rely on (re-check if the code changes)

- **From 1.2.0 Orgodesk is free** (Rex, 2026-12-07): no trial, no key, no licence check of its own. The 2026-12-07
  changes to EULA, PRIVACY and REFUNDS are marked `[[Rex]]` for his review.
- Layout, settings and logs are stored only in `%APPDATA%\orgodesk`. A `license.json` there and the `TrialStart` and
  `Activated` values in `HKCU\Software\Orgodesk`, left by versions before 1.2.0, are never read or deleted.
- The only licence is the AI connection's (crc-appshell `CommandLicense`, suite bundle): its key and the bundle's
  product id go to `api.gumroad.com` only when command mode is used. Its record is in `%LOCALAPPDATA%\Orgo\premium`.
- Network traffic otherwise: the version file, when `UpdateUrl` is set. No analytics, no crash upload, no ads.
- The uninstaller offers to delete the data folder; it never touches `HKCU\Software\Orgodesk`.
