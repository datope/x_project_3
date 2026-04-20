# XRacing Discord Manager

This tool helps you maintain a clean, professional Discord server structure for XRacing.

## Setup

1. **Install dependencies:**
   ```bash
   cd discord-bot
   npm install
   ```

2. **Configure:**
   - Copy `.env.example` to `.env`
   - Put your bot token in `DISCORD_TOKEN=...`
   - Put your Server ID in `GUILD_ID=...`

3. **Run the sync:**
   ```bash
   npm run sync
   ```

## What it does:

- Creates well-organized categories:
  - 📌 INFORMATION
  - 💬 GENERAL (`#all`, `#ru`)
  - 📰 NEWS & UPDATES (`#news`, `#news-ru`)
  - 🛠 SUPPORT (`#bug-reports`, `#suggestions`, `#help`)

- Sets proper channel topics in English + Russian where needed
- Beautifies voice channels with emojis and English names
- Uses clean professional naming

## Important Notes:

- **Your main channel name will not be changed**
- The bot needs **Manage Channels** permission
- Run this script when you're ready — it will create missing channels and update existing ones
- Voice channels are improved but not deleted

## Reset Token

**SECURITY:** After using this, go to Discord Developer Portal and **reset your bot token**. Never share it.

---

Made for XRacing community.
