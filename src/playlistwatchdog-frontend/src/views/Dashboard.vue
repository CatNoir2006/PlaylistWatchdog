<template>
  <div class="space-y-8">
    <div class="flex items-center justify-between">
      <div>
        <h1 class="text-3xl font-extrabold text-white tracking-tight font-display">Dashboard</h1>
        <p class="text-slate-400 text-sm mt-1">Übersicht über deine überwachten YouTube-Playlists und Aktivitäten.</p>
      </div>
      
      <button 
        @click="loadData" 
        class="bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-300 rounded-xl px-4 py-2 text-sm font-medium transition duration-200 flex items-center gap-2 focus:ring-1 focus:ring-slate-700 outline-none"
        :disabled="loading"
      >
        <svg xmlns="http://www.w3.org/2000/svg" class="h-4 w-4" :class="{ 'animate-spin': loading }" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 4v5h5M20 20v-5h-5" />
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M20.49 9A9 9 0 0 0 5.64 5.64L4 4m16 16l-1.64-1.64A9 9 0 0 1 3.51 15" />
        </svg>
        <span>Aktualisieren</span>
      </button>
    </div>

    <!-- Loading Skeleton -->
    <div v-if="loading && stats.totalPlaylists === 0" class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
      <div v-for="i in 4" :key="i" class="h-32 bg-slate-900/30 border border-slate-900 rounded-2xl animate-pulse"></div>
    </div>

    <!-- Stats Grid -->
    <div v-else class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
      <!-- Total Playlists -->
      <div class="glass-card p-6 rounded-2xl relative overflow-hidden glow-indigo">
        <div class="flex items-center justify-between">
          <span class="text-slate-400 text-xs font-semibold uppercase tracking-wider">Playlists</span>
          <div class="w-10 h-10 bg-indigo-500/10 rounded-xl flex items-center justify-center text-indigo-400">
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M8 4H6a2 2 0 00-2 2v12a2 2 0 002 2h12a2 2 0 002-2V6a2 2 0 00-2-2h-2m-4-1v8m0 0l3-3m-3 3L9 8m-5 5h2.586a1 1 0 01.707.293l2.414 2.414a1 1 0 00.707.293h3.172a1 1 0 00.707-.293l2.414-2.414a1 1 0 01.707-.293H20" />
            </svg>
          </div>
        </div>
        <div class="mt-4">
          <div class="text-3xl font-extrabold text-white tracking-tight font-display">{{ stats.totalPlaylists }}</div>
          <div class="text-xs text-slate-400 mt-1">Insgesamt überwacht</div>
        </div>
      </div>

      <!-- Active Playlists -->
      <div class="glass-card p-6 rounded-2xl relative overflow-hidden glow-emerald">
        <div class="flex items-center justify-between">
          <span class="text-slate-400 text-xs font-semibold uppercase tracking-wider">Erfolgreich</span>
          <div class="w-10 h-10 bg-emerald-500/10 rounded-xl flex items-center justify-center text-emerald-400">
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
          </div>
        </div>
        <div class="mt-4">
          <div class="text-3xl font-extrabold text-white tracking-tight font-display">{{ stats.activePlaylists }}</div>
          <div class="text-xs text-slate-400 mt-1">Ohne Fehler synchronisiert</div>
        </div>
      </div>

      <!-- Failing Playlists -->
      <div class="glass-card p-6 rounded-2xl relative overflow-hidden" :class="stats.failingPlaylists > 0 ? 'glow-rose border-rose-500/20' : 'glow-indigo'">
        <div class="flex items-center justify-between">
          <span class="text-slate-400 text-xs font-semibold uppercase tracking-wider">Fehlgeschlagen</span>
          <div class="w-10 h-10 rounded-xl flex items-center justify-center" :class="stats.failingPlaylists > 0 ? 'bg-rose-500/10 text-rose-400' : 'bg-slate-800 text-slate-400'">
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
            </svg>
          </div>
        </div>
        <div class="mt-4">
          <div class="text-3xl font-extrabold tracking-tight font-display" :class="stats.failingPlaylists > 0 ? 'text-rose-400' : 'text-white'">{{ stats.failingPlaylists }}</div>
          <div class="text-xs text-slate-400 mt-1">Synchronisations-Fehler</div>
        </div>
      </div>

      <!-- Total Missing Videos -->
      <div class="glass-card p-6 rounded-2xl relative overflow-hidden" :class="stats.missingVideos > 0 ? 'glow-rose' : 'glow-indigo'">
        <div class="flex items-center justify-between">
          <span class="text-slate-400 text-xs font-semibold uppercase tracking-wider">Entfernte Videos</span>
          <div class="w-10 h-10 rounded-xl flex items-center justify-center" :class="stats.missingVideos > 0 ? 'bg-rose-500/10 text-rose-400' : 'bg-slate-800 text-slate-400'">
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
            </svg>
          </div>
        </div>
        <div class="mt-4">
          <div class="text-3xl font-extrabold tracking-tight font-display" :class="stats.missingVideos > 0 ? 'text-rose-400' : 'text-white'">{{ stats.missingVideos }}</div>
          <div class="text-xs text-slate-400 mt-1">Nicht mehr verfügbar</div>
        </div>
      </div>
    </div>

    <!-- Activity Log & Watchdog State -->
    <div class="grid grid-cols-1 lg:grid-cols-3 gap-8">
      <!-- Recent Changes (timeline format) -->
      <div class="lg:col-span-2 glass-card p-6 rounded-2xl">
        <h2 class="text-xl font-bold text-white tracking-tight font-display mb-6">Letzte Änderungen</h2>

        <div v-if="loading && recentChanges.length === 0" class="space-y-4">
          <div v-for="i in 3" :key="i" class="h-16 bg-slate-900/40 rounded-xl animate-pulse"></div>
        </div>

        <div v-else-if="recentChanges.length === 0" class="flex flex-col items-center justify-center py-12 text-center">
          <div class="w-12 h-12 bg-slate-900 rounded-full flex items-center justify-center text-slate-500 mb-3">
            <svg xmlns="http://www.w3.org/2000/svg" class="h-6 w-6" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
          </div>
          <p class="text-slate-400 text-sm font-medium">Bislang keine Änderungen erfasst.</p>
          <p class="text-slate-500 text-xs mt-1">Alle Videos sind vorhanden und synchron.</p>
        </div>

        <div v-else class="relative border-l border-slate-800 pl-6 space-y-6">
          <div 
            v-for="change in recentChanges" 
            :key="change.id" 
            class="relative"
          >
            <!-- Timeline dot -->
            <span class="absolute -left-[31px] top-1.5 flex h-4 w-4 items-center justify-center rounded-full bg-slate-950 border-2"
                  :class="change.changeType === 0 ? 'border-rose-500 text-rose-500' : 'border-emerald-500 text-emerald-500'">
              <span class="h-1.5 w-1.5 rounded-full" :class="change.changeType === 0 ? 'bg-rose-500' : 'bg-emerald-500'"></span>
            </span>

            <div class="bg-slate-900/25 hover:bg-slate-900/50 border border-slate-900/60 p-4 rounded-xl transition duration-150">
              <div class="flex flex-wrap items-center justify-between gap-2">
                <div class="flex items-center gap-2">
                  <span class="text-xs px-2 py-0.5 rounded-md font-semibold"
                        :class="change.changeType === 0 ? 'bg-rose-500/10 text-rose-400' : 'bg-emerald-500/10 text-emerald-400'">
                    {{ change.changeType === 0 ? 'ENTFERNT' : 'WIEDERGEFUNDEN' }}
                  </span>
                  <span class="text-xs text-slate-500 font-medium">in {{ change.playlistName }}</span>
                </div>
                <span class="text-xs text-slate-400">{{ formatDate(change.timestamp) }}</span>
              </div>
              <h3 class="text-sm font-bold text-white mt-2">{{ change.title }}</h3>
              <div class="flex items-center justify-between mt-2 gap-4">
                <span class="text-xs text-slate-400">Kanal: {{ change.channel }}</span>
                <a 
                  :href="'https://www.youtube.com/watch?v=' + change.videoId" 
                  target="_blank"
                  class="text-xs text-indigo-400 hover:text-indigo-300 font-semibold flex items-center gap-1 hover:underline"
                >
                  <span>Video ID: {{ change.videoId }}</span>
                  <svg xmlns="http://www.w3.org/2000/svg" class="h-3.5 w-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M10 6H6a2 2 0 00-2 2v10a2 2 0 002 2h10a2 2 0 002-2v-4M14 4h6m0 0v6m0-6L10 14" />
                  </svg>
                </a>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- Quick Tips & Scheduler Info -->
      <div class="space-y-6">
        <div class="glass-card p-6 rounded-2xl">
          <h2 class="text-lg font-bold text-white tracking-tight font-display mb-4">Hintergrund-Dienst</h2>
          <div class="space-y-4 text-sm">
            <div class="flex justify-between items-center py-2 border-b border-slate-900">
              <span class="text-slate-400">Scheduler-Intervall</span>
              <span class="text-white font-medium">10 Sekunden</span>
            </div>
            <div class="flex justify-between items-center py-2 border-b border-slate-900">
              <span class="text-slate-400">Parallelität-Limit</span>
              <span class="text-white font-medium">Max. 2 Playlists</span>
            </div>
            <div class="flex justify-between items-center py-2 border-b border-slate-900">
              <span class="text-slate-400">Item-Limit pro Playlist</span>
              <span class="text-white font-medium">10.000 Items</span>
            </div>
            <div class="flex justify-between items-center py-2">
              <span class="text-slate-400">Datenbanktyp</span>
              <span class="text-white font-medium">SQLite (Persistent)</span>
            </div>
          </div>
        </div>

        <div class="glass-card p-6 rounded-2xl bg-gradient-to-tr from-slate-900/60 to-indigo-950/20 border-indigo-500/10">
          <h2 class="text-lg font-bold text-white tracking-tight font-display mb-2">Wie es funktioniert</h2>
          <p class="text-slate-400 text-xs leading-relaxed">
            Playlist Watchdog speichert die Metadaten jedes Videos lokal ab. Wenn YouTube ein Video aus einer Playlist entfernt oder sperrt, bleibt der Name und Kanalname in der Datenbank erhalten. Der Watchdog meldet die Änderung sofort per Discord Embed, ntfy Push oder Webhook an externe Dienste.
          </p>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue';
import { apiFetch } from '../api';

const loading = ref(false);
const stats = ref({
  totalPlaylists: 0,
  activePlaylists: 0,
  failingPlaylists: 0,
  missingVideos: 0
});
const recentChanges = ref([]);

const loadData = async () => {
  loading.value = true;
  try {
    const playlists = await apiFetch('/playlists');
    
    // Calculate stats
    stats.value.totalPlaylists = playlists.length;
    stats.value.activePlaylists = playlists.filter(p => p.lastSyncStatus === true).length;
    stats.value.failingPlaylists = playlists.filter(p => p.lastSyncStatus === false).length;
    stats.value.missingVideos = playlists.reduce((acc, p) => acc + (p.missingVideos || 0), 0);

    const logsResult = await apiFetch('/logs?limit=5');
    recentChanges.value = logsResult?.items || [];
  } catch (err) {
    console.error('Failed to load dashboard data:', err);
  } finally {
    loading.value = false;
  }
};

const formatDate = (dateString) => {
  if (!dateString) return '';
  const date = new Date(dateString);
  return date.toLocaleString('de-DE', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  });
};

onMounted(() => {
  loadData();
});
</script>
