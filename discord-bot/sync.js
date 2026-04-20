require('dotenv').config({ path: './.env' });
const { Client, GatewayIntentBits, ChannelType, PermissionsBitField } = require('discord.js');
const config = require('./config/channels.js');
const path = require('path');

const envPath = path.resolve(__dirname, '.env');
require('dotenv').config({ path: envPath });

console.log('📍 Loading .env from:', envPath);

const client = new Client({
  intents: [ GatewayIntentBits.Guilds ]
});

client.once('ready', async () => {
  console.log(`✅ Bot logged in as ${client.user.tag}`);
  
  const guildId = process.env.GUILD_ID;
  const guild = await client.guilds.fetch(guildId);
  console.log(`🔧 Managing server: ${guild.name} (${guild.id})\n`);

  try {
    await cleanupAndBeautify(guild);
    console.log('\n🎉 XRacing Discord successfully cleaned and beautified!');
  } catch (error) {
    console.error('💥 Error:', error);
  } finally {
    await client.destroy();
    console.log('👋 Bot disconnected.');
  }
});

async function cleanupAndBeautify(guild) {
  console.log('🧹 Starting cleanup + beautification...\n');

  // === 1. CLEANUP OLD CHANNELS ===
  console.log('🗑️  Finding old channels to delete...');
  const channelsToDelete = [];

  guild.channels.cache.forEach(channel => {
    if (channel.type === ChannelType.GuildText) {
      const name = channel.name.toLowerCase();
      const shouldKeep = config.keepChannels.some(keep => 
        keep.toLowerCase() === name || 
        keep.toLowerCase().includes(name) ||
        name.includes(keep.toLowerCase().replace(/[^a-zа-я]/g, ''))
      );
      
      if (!shouldKeep && !channel.name.includes('・')) { // don't delete already cleaned ones
        channelsToDelete.push(channel);
        console.log(`   - Will delete: #${channel.name}`);
      }
    }
  });

  if (channelsToDelete.length > 0) {
    console.log(`\n⚠️  Found ${channelsToDelete.length} old channels to delete.`);
    console.log('Continuing with deletion...\n');
    
    for (const ch of channelsToDelete) {
      try {
        await ch.delete();
        console.log(`🗑️  Deleted: #${ch.name}`);
      } catch (e) {
        console.log(`⚠️  Could not delete #${ch.name}: ${e.message}`);
      }
    }
  } else {
    console.log('✅ No old text channels found to clean up.\n');
  }

  // === 2. CREATE / UPDATE CATEGORIES AND CHANNELS ===
  console.log('🏗️  Setting up new structure with emojis...\n');

  for (const categoryConfig of config.categories) {
    console.log(`📂 Category: ${categoryConfig.name}`);
    
    let category = guild.channels.cache.find(c => 
      c.type === ChannelType.GuildCategory && c.name === categoryConfig.name
    );

    if (!category) {
      category = await guild.channels.create({
        name: categoryConfig.name,
        type: ChannelType.GuildCategory,
      });
      console.log(`  ➕ Created category`);
    }

    for (const ch of categoryConfig.channels) {
      await createOrUpdateChannel(guild, category, ch);
    }
  }

  // === 3. VOICE CHANNELS ===
  console.log('\n🔊 Updating Voice Channels...');
  await setupVoiceChannels(guild);

  console.log('\n✨ Done! Your server now has clean emoji-prefixed channels.');
}

async function createOrUpdateChannel(guild, category, channelConfig) {
  const existing = guild.channels.cache.find(c => 
    c.name === channelConfig.name || 
    c.name.toLowerCase() === channelConfig.name.toLowerCase()
  );

  if (existing) {
    console.log(`  🔄 Updated: ${existing.name}`);
    try {
      await existing.edit({
        name: channelConfig.name,
        topic: channelConfig.topic || '',
        parent: category.id,
      });
    } catch (e) {}
  } else {
    console.log(`  ➕ Created: ${channelConfig.name}`);
    try {
      await guild.channels.create({
        name: channelConfig.name,
        type: ChannelType.GuildText,
        topic: channelConfig.topic || '',
        parent: category.id,
      });
    } catch (e) {
      console.log(`    ⚠️  ${e.message}`);
    }
  }
}

async function setupVoiceChannels(guild) {
  let voiceCategory = guild.channels.cache.find(c => 
    c.type === ChannelType.GuildCategory && c.name === config.voiceCategory.name
  );

  if (!voiceCategory) {
    voiceCategory = await guild.channels.create({
      name: config.voiceCategory.name,
      type: ChannelType.GuildCategory,
    });
    console.log(`  ➕ Created voice category`);
  }

  for (const vc of config.voiceCategory.channels) {
    const existing = guild.channels.cache.find(c => 
      c.type === ChannelType.GuildVoice && 
      c.parentId === voiceCategory.id &&
      (c.name.includes(vc.name.split(' ')[1] || vc.name))
    );

    if (existing) {
      console.log(`  🔄 Updated voice: ${existing.name} → ${vc.name}`);
      try {
        await existing.edit({ name: vc.name, userLimit: vc.userLimit || 0, parent: voiceCategory.id });
      } catch (e) {}
    } else {
      console.log(`  ➕ Created voice: ${vc.name}`);
      try {
        await guild.channels.create({
          name: vc.name,
          type: ChannelType.GuildVoice,
          userLimit: vc.userLimit || 0,
          parent: voiceCategory.id,
        });
      } catch (e) {}
    }
  }
}

const token = process.env.DISCORD_TOKEN;
if (!token) {
  console.error('❌ No token found!');
  process.exit(1);
}

console.log('🚀 Starting cleanup + emoji beautification...');
client.login(token).catch(err => {
  console.error('❌ Login error:', err.message);
});
