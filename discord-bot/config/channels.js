/**
 * XRacing Discord Server Structure - Final Clean Version
 * With emojis and cleanup logic
 */

module.exports = {
  categories: [
    {
      name: "📌 INFORMATION",
      channels: [
        {
          name: "👋・welcome",
          type: "text",
          topic: "Welcome to XRacing! • Official racing community",
          position: 0
        },
        {
          name: "📜・rules",
          type: "text",
          topic: "Server rules and guidelines. Please read before chatting.",
          position: 1
        },
        {
          name: "📣・announcements",
          type: "text",
          topic: "Official news, updates, and events from the XRacing team",
          position: 2,
          slowmode: 300
        }
      ]
    },
    {
      name: "💬 GENERAL",
      channels: [
        {
          name: "🌍・all",
          type: "text",
          topic: "🌍 General chat - English primary • Talk about anything racing related",
          position: 10
        },
        {
          name: "🇷🇺・ru",
          type: "text",
          topic: "🇷🇺 Русскоязычный чат • Общаемся на русском",
          position: 11
        }
      ]
    },
    {
      name: "📰 NEWS & UPDATES",
      channels: [
        {
          name: "📰・news",
          type: "text",
          topic: "📰 Official XRacing news, patch notes, and events (English)",
          position: 20,
          slowmode: 1800
        },
        {
          name: "📰・news-ru",
          type: "text",
          topic: "📰 Новости XRacing на русском языке",
          position: 21,
          slowmode: 1800
        }
      ]
    },
    {
      name: "🛠 SUPPORT",
      channels: [
        {
          name: "🐛・bug-reports",
          type: "text",
          topic: "🐛 Bug reports and technical issues • Use the template",
          position: 30
        },
        {
          name: "💡・suggestions",
          type: "text",
          topic: "💡 Suggestions and feature requests • Help us make XRacing better",
          position: 31
        },
        {
          name: "❓・help",
          type: "text",
          topic: "❓ Get help from community and staff",
          position: 32
        }
      ]
    }
  ],

  voiceCategory: {
    name: "🔊 VOICE CHANNELS",
    channels: [
      { name: "🔊 Lounge", type: "voice", userLimit: 0 },
      { name: "🎮 Racing", type: "voice", userLimit: 8 },
      { name: "💬 Off Topic", type: "voice", userLimit: 0 },
      { name: "🎤 Recording", type: "voice", userLimit: 6 }
    ]
  },

  // List of all channels we want to keep (for cleanup)
  keepChannels: [
    "👋・welcome",
    "📜・rules",
    "📣・announcements",
    "🌍・all",
    "🇷🇺・ru",
    "📰・news",
    "📰・news-ru",
    "🐛・bug-reports",
    "💡・suggestions",
    "❓・help"
  ],

  // Voice channels (we update them but don't delete old ones unless they are duplicates)
  protectedVoiceNames: ["Lounge", "Racing", "Off Topic", "Recording"]
};
