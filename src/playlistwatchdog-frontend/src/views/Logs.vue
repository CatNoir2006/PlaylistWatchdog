<template>
  <div class="space-y-6">
    <div>
      <h1 class="text-3xl font-extrabold text-white tracking-tight font-display">Verlauf</h1>
      <p class="text-slate-400 text-sm mt-1 font-sans">Globaler Änderungsverlauf aller überwachten Playlists.</p>
    </div>

    <!-- Filters Bar -->
    <div class="glass-card p-6 rounded-2xl flex flex-wrap gap-4 items-center">
      <!-- Playlist Filter -->
      <div class="w-full md:w-64">
        <label for="filter-playlist" class="block text-[10px] font-semibold text-slate-400 uppercase tracking-widest mb-1.5">Playlist</label>
        <select 
          id="filter-playlist" 
          v-model="selectedPlaylist" 
          @change="resetAndFetch"
          class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 text-white text-xs rounded-xl px-3 py-2.5 outline-none transition"
        >
          <option :value="null">Alle Playlists</option>
          <option v-for="p in playlists" :key="p.id" :value="p.id">{{ p.name }}</option>
        </select>
      </div>

      <!-- Change Type Filter -->
      <div class="w-full md:w-48">
        <label for="filter-type" class="block text-[10px] font-semibold text-slate-400 uppercase tracking-widest mb-1.5">Ereignistyp</label>
        <select 
          id="filter-type" 
          v-model="selectedType" 
          @change="resetAndFetch"
          class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 text-white text-xs rounded-xl px-3 py-2.5 outline-none transition"
        >
          <option :value="null">Alle Ereignisse</option>
          <option :value="0">Nur Entfernte (Removed)</option>
          <option :value="1">Nur Wiedergefundene (Reappeared)</option>
        </select>
      </div>

      <!-- Reload button -->
      <button 
        @click="fetchLogs" 
        class="mt-5 px-4 py-2.5 bg-slate-950 hover:bg-slate-900 border border-slate-800 text-slate-300 text-xs font-semibold rounded-xl transition flex items-center gap-1.5 outline-none"
        :disabled="loading"
      >
        <svg xmlns="http://www.w3.org/2000/svg" class="h-4 w-4" :class="{ 'animate-spin': loading }" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 4v5h5M20 20v-5h-5" />
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M20.49 9A9 9 0 0 0 5.64 5.64L4 4m16 16l-1.64-1.64A9 9 0 0 1 3.51 15" />
        </svg>
        <span>Aktualisieren</span>
      </button>
    </div>

    <!-- Logs Table -->
    <div class="glass-card p-6 rounded-2xl">
      <div v-if="loading && logs.length === 0" class="space-y-4">
        <div v-for="i in 5" :key="i" class="h-16 bg-slate-950/40 border border-slate-900 rounded-xl animate-pulse"></div>
      </div>

      <div v-else-if="logs.length === 0" class="text-center py-20 text-slate-500 text-sm">
        Keine Logeinträge für die ausgewählten Filter gefunden.
      </div>

      <div v-else class="space-y-4">
        <div 
          v-for="log in logs" 
          :key="log.id" 
          class="bg-slate-950/30 hover:bg-slate-950/50 border border-slate-900/60 p-4 rounded-xl transition flex flex-col md:flex-row md:items-center justify-between gap-4"
        >
          <div class="space-y-2 min-w-0 flex-1">
            <div class="flex items-center gap-2 flex-wrap text-xs text-slate-500">
              <span class="px-2 py-0.5 rounded font-bold"
                    :class="log.changeType === 0 ? 'bg-rose-500/10 text-rose-400 border border-rose-500/20' : 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20'">
                {{ log.changeType === 0 ? 'ENTFERNT' : 'WIEDERGEFUNDEN' }}
              </span>
              <span>in</span>
              <span class="text-slate-400 font-semibold truncate">{{ log.playlistName }}</span>
              <span class="text-slate-700">•</span>
              <span>{{ formatDate(log.timestamp) }}</span>
            </div>
            
            <h3 class="text-sm font-bold text-white tracking-tight" :class="log.changeType === 0 ? 'text-rose-400/90' : 'text-slate-100'">
              {{ log.title }}
            </h3>

            <div class="flex items-center gap-4 text-xs text-slate-400 flex-wrap">
              <span>Kanal: {{ log.channel }}</span>
              <span class="text-slate-700">|</span>
              <a 
                :href="'https://www.youtube.com/watch?v=' + log.videoId" 
                target="_blank" 
                class="text-indigo-400 font-semibold hover:underline flex items-center gap-0.5"
              >
                <span>ID: {{ log.videoId }}</span>
                <svg xmlns="http://www.w3.org/2000/svg" class="h-3 w-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M10 6H6a2 2 0 00-2 2v10a2 2 0 002 2h10a2 2 0 002-2v-4M14 4h6m0 0v6m0-6L10 14" />
                </svg>
              </a>
            </div>
          </div>
        </div>

        <!-- Pagination -->
        <div v-if="totalPages > 1" class="flex justify-between items-center pt-4 border-t border-slate-900">
          <button 
            @click="prevPage" 
            :disabled="page === 1"
            class="px-3 py-1.5 bg-slate-900 hover:bg-slate-800 disabled:opacity-50 text-slate-300 rounded-lg text-xs transition font-semibold"
          >
            Zurück
          </button>
          <span class="text-xs text-slate-500">Seite {{ page }} von {{ totalPages }}</span>
          <button 
            @click="nextPage" 
            :disabled="page === totalPages"
            class="px-3 py-1.5 bg-slate-900 hover:bg-slate-800 disabled:opacity-50 text-slate-300 rounded-lg text-xs transition font-semibold"
          >
            Weiter
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue';
import { apiFetch } from '../api';

const logs = ref([]);
const playlists = ref([]);
const loading = ref(false);

const selectedPlaylist = ref(null);
const selectedType = ref(null);

const page = ref(1);
const limit = 50;
const totalLogs = ref(0);
const totalPages = ref(1);

const fetchPlaylists = async () => {
  try {
    playlists.value = await apiFetch('/playlists');
  } catch (err) {
    console.error('Failed to load playlists:', err);
  }
};

const fetchLogs = async () => {
  loading.value = true;
  const offset = (page.value - 1) * limit;
  let url = `/logs?limit=${limit}&offset=${offset}`;

  if (selectedPlaylist.value) {
    url += `&playlistId=${selectedPlaylist.value}`;
  }

  if (selectedType.value !== null) {
    url += `&type=${selectedType.value}`;
  }

  try {
    const data = await apiFetch(url);
    logs.value = data?.items || [];
    totalLogs.value = data?.total || 0;
    totalPages.value = Math.ceil(totalLogs.value / limit) || 1;
  } catch (err) {
    console.error('Failed to load logs:', err);
  } finally {
    loading.value = false;
  }
};

const resetAndFetch = () => {
  page.value = 1;
  fetchLogs();
};

const prevPage = () => {
  if (page.value > 1) {
    page.value--;
    fetchLogs();
  }
};

const nextPage = () => {
  if (page.value < totalPages.value) {
    page.value++;
    fetchLogs();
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
  fetchPlaylists();
  fetchLogs();
});
</script>
