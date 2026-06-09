<template>
  <div class="space-y-8">
    <!-- Header / Back button -->
    <div class="flex items-center gap-4">
      <button 
        @click="$emit('back')" 
        class="bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-400 hover:text-white rounded-xl p-2.5 transition outline-none"
      >
        <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M10 19l-7-7m0 0l7-7m-7 7h18" />
        </svg>
      </button>
      <div>
        <div class="text-xs font-semibold text-slate-500 uppercase tracking-widest">Playlist-Details</div>
        <h1 class="text-2xl font-extrabold text-white tracking-tight font-display mt-0.5">{{ playlist.name || 'Lade...' }}</h1>
      </div>
    </div>

    <!-- Error notice -->
    <div v-if="playlist.lastSyncStatus === false" class="bg-rose-500/10 border border-rose-500/20 p-4 rounded-xl text-rose-400 text-sm flex gap-3">
      <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5 shrink-0 mt-0.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
      </svg>
      <div>
        <div class="font-bold">Synchronisationsfehler</div>
        <div class="text-xs text-rose-400/80 mt-0.5">{{ playlist.lastSyncError }}</div>
      </div>
    </div>

    <!-- Layout Grid -->
    <div class="grid grid-cols-1 lg:grid-cols-3 gap-8">
      
      <!-- Video List & Search -->
      <div class="lg:col-span-2 space-y-4">
        <div class="glass-card p-6 rounded-2xl space-y-6">
          <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <h2 class="text-lg font-bold text-white tracking-tight font-display">Gesicherte Videos ({{ totalVideos }})</h2>
            
            <!-- Export dropdown -->
            <div class="flex gap-2 shrink-0">
              <button 
                @click="handleExport('csv')" 
                class="px-3 py-1.5 bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-300 rounded-lg text-xs font-semibold transition"
              >
                CSV Export
              </button>
              <button 
                @click="handleExport('json')" 
                class="px-3 py-1.5 bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-300 rounded-lg text-xs font-semibold transition"
              >
                JSON Export
              </button>
            </div>
          </div>

          <!-- Filters -->
          <div class="flex flex-col sm:flex-row gap-3">
            <div class="flex-1 relative">
              <input 
                v-model="searchQuery" 
                @input="debouncedSearch"
                type="text" 
                placeholder="Suche nach Titel, Kanal oder Video-ID..."
                class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 text-white text-xs rounded-xl px-3 py-2.5 pl-8 outline-none transition"
              />
              <span class="absolute left-2.5 top-3 text-slate-600">
                <svg xmlns="http://www.w3.org/2000/svg" class="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
                </svg>
              </span>
            </div>

            <select 
              v-model="statusFilter" 
              @change="fetchVideos"
              class="bg-slate-950/60 border border-slate-800 hover:border-slate-700 text-white text-xs rounded-xl px-3 py-2.5 outline-none transition"
            >
              <option value="all">Alle Status</option>
              <option value="present">Aktiv (Vorhanden)</option>
              <option value="missing">Entfernt (Nicht verfügbar)</option>
            </select>
          </div>

          <!-- Videos Table / List -->
          <div v-if="loadingVideos" class="space-y-3 py-4">
            <div v-for="i in 5" :key="i" class="h-12 bg-slate-950/40 border border-slate-900 rounded-xl animate-pulse"></div>
          </div>

          <div v-else-if="videos.length === 0" class="text-center py-12 text-slate-500 text-sm">
            Keine Videos entsprechend den Filterkriterien gefunden.
          </div>

          <div v-else class="divide-y divide-slate-900 border-t border-slate-900">
            <div 
              v-for="video in videos" 
              :key="video.id" 
              class="py-3 flex items-center justify-between gap-4 transition"
              :class="!video.isPresent ? 'text-rose-400 bg-rose-500/[0.02]' : ''"
            >
              <div class="min-w-0 flex-1 space-y-1">
                <div class="flex items-center gap-2 flex-wrap">
                  <span 
                    v-if="!video.isPresent" 
                    class="text-[9px] bg-rose-500/10 text-rose-400 border border-rose-500/20 font-bold px-1.5 py-0.5 rounded uppercase tracking-wider shrink-0"
                  >
                    Entfernt
                  </span>
                  <h3 class="text-sm font-bold truncate" :class="video.isPresent ? 'text-slate-100' : 'text-rose-400/90'">
                    {{ video.title }}
                  </h3>
                </div>
                <div class="flex items-center gap-3 text-xs text-slate-400 flex-wrap">
                  <span>{{ video.channel }}</span>
                  <span class="text-slate-700">•</span>
                  <a 
                    :href="'https://www.youtube.com/watch?v=' + video.videoId" 
                    target="_blank"
                    class="hover:underline text-indigo-400 font-semibold flex items-center gap-0.5"
                  >
                    <span>ID: {{ video.videoId }}</span>
                    <svg xmlns="http://www.w3.org/2000/svg" class="h-3 w-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M10 6H6a2 2 0 00-2 2v10a2 2 0 002 2h10a2 2 0 002-2v-4M14 4h6m0 0v6m0-6L10 14" />
                    </svg>
                  </a>
                </div>
              </div>

              <!-- Seen timestamps -->
              <div class="text-right text-[10px] text-slate-500 shrink-0 hidden sm:block">
                <div>Erfasst: {{ formatDate(video.firstSeen) }}</div>
                <div>Aktiv: {{ formatDate(video.lastSeen) }}</div>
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

      <!-- Playlist Info Panel & Local Change History -->
      <div class="space-y-6">
        <!-- Playlist details summary card -->
        <div class="glass-card p-6 rounded-2xl">
          <h2 class="text-lg font-bold text-white tracking-tight font-display mb-4">Überwachung</h2>
          <div class="space-y-3 text-xs">
            <div class="flex justify-between py-2 border-b border-slate-900">
              <span class="text-slate-400">Intervall:</span>
              <span class="text-white font-medium">{{ playlist.cronExpressionOrInterval }}</span>
            </div>
            <div class="flex justify-between py-2 border-b border-slate-900">
              <span class="text-slate-400">Letzter Check:</span>
              <span class="text-white font-medium">{{ formatDate(playlist.lastChecked) }}</span>
            </div>
            <div class="flex justify-between py-2 border-b border-slate-900">
              <span class="text-slate-400">Benachrichtigungen:</span>
              <span class="text-white font-medium">
                {{ playlist.notificationChannels?.length || 0 }} Kanäle
              </span>
            </div>
            <div class="py-1">
              <a 
                :href="playlist.url" 
                target="_blank"
                class="w-full bg-slate-950/60 border border-slate-800 hover:bg-slate-900 text-slate-300 rounded-xl py-2 px-3 transition flex items-center justify-center gap-1.5 font-semibold"
              >
                <span>In YouTube öffnen</span>
                <svg xmlns="http://www.w3.org/2000/svg" class="h-3.5 w-3.5" viewBox="0 0 20 20" fill="currentColor">
                  <path d="M11 3a1 1 0 100 2h2.586l-6.293 6.293a1 1 0 101.414 1.414L15 6.414V9a1 1 0 102 0V4a1 1 0 00-1-1h-5z" />
                </svg>
              </a>
            </div>
          </div>
        </div>

        <!-- Local playlist changes -->
        <div class="glass-card p-6 rounded-2xl">
          <h2 class="text-lg font-bold text-white tracking-tight font-display mb-4">Verlauf</h2>
          
          <div v-if="loadingLogs" class="space-y-3">
            <div v-for="i in 3" :key="i" class="h-14 bg-slate-950/40 rounded-xl animate-pulse"></div>
          </div>

          <div v-else-if="playlistLogs.length === 0" class="text-center py-6 text-slate-500 text-xs">
            Bislang keine Änderungen für diese Playlist protokolliert.
          </div>

          <div v-else class="space-y-4 max-h-[400px] overflow-y-auto pr-1">
            <div 
              v-for="log in playlistLogs" 
              :key="log.id"
              class="bg-slate-950/40 border border-slate-900 p-3 rounded-xl space-y-1.5"
            >
              <div class="flex items-center justify-between gap-2">
                <span 
                  class="text-[9px] font-bold px-1.5 py-0.5 rounded"
                  :class="log.changeType === 0 ? 'bg-rose-500/10 text-rose-400 border border-rose-500/20' : 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20'"
                >
                  {{ log.changeType === 0 ? 'ENTFERNT' : 'WIEDERGEFUNDEN' }}
                </span>
                <span class="text-[10px] text-slate-500">{{ formatDateShort(log.timestamp) }}</span>
              </div>
              <h4 class="text-xs font-bold text-white truncate">{{ log.title }}</h4>
              <div class="text-[10px] text-slate-400">ID: {{ log.videoId }}</div>
            </div>
          </div>
        </div>

      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue';
import { apiFetch } from '../api';

const props = defineProps({
  playlistId: String
});

defineEmits(['back']);

const playlist = ref({});
const videos = ref([]);
const playlistLogs = ref([]);

const totalVideos = ref(0);
const page = ref(1);
const limit = 50;
const totalPages = ref(1);

const loadingVideos = ref(false);
const loadingLogs = ref(false);

const searchQuery = ref('');
const statusFilter = ref('all');

let searchTimeout = null;

const loadPlaylistDetails = async () => {
  try {
    playlist.value = await apiFetch(`/playlists/${props.playlistId}`);
  } catch (err) {
    console.error('Failed to load playlist info:', err);
  }
};

const fetchVideos = async () => {
  loadingVideos.value = true;
  const offset = (page.value - 1) * limit;
  try {
    const data = await apiFetch(
      `/playlists/${props.playlistId}/videos?search=${encodeURIComponent(searchQuery.value)}&status=${statusFilter.value}&limit=${limit}&offset=${offset}`
    );
    videos.value = data?.items || [];
    totalVideos.value = data?.total || 0;
    totalPages.value = Math.ceil(totalVideos.value / limit) || 1;
  } catch (err) {
    console.error('Failed to load playlist videos:', err);
  } finally {
    loadingVideos.value = false;
  }
};

const fetchLogs = async () => {
  loadingLogs.value = true;
  try {
    const data = await apiFetch(`/logs?playlistId=${props.playlistId}&limit=20`);
    playlistLogs.value = data?.items || [];
  } catch (err) {
    console.error('Failed to load playlist logs:', err);
  } finally {
    loadingLogs.value = false;
  }
};

const debouncedSearch = () => {
  clearTimeout(searchTimeout);
  searchTimeout = setTimeout(() => {
    page.value = 1;
    fetchVideos();
  }, 300);
};

const prevPage = () => {
  if (page.value > 1) {
    page.value--;
    fetchVideos();
  }
};

const nextPage = () => {
  if (page.value < totalPages.value) {
    page.value++;
    fetchVideos();
  }
};

const handleExport = async (format) => {
  try {
    const response = await apiFetch(`/playlists/${props.playlistId}/export?format=${format}`);
    const blob = await response.blob();
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    
    const disposition = response.headers.get('content-disposition');
    let filename = `${playlist.value.name.replace(/ /g, '_')}_metadata.${format}`;
    if (disposition && disposition.indexOf('filename=') !== -1) {
      filename = disposition.split('filename=')[1].trim().replace(/['"]/g, '');
    }
    
    link.setAttribute('download', filename);
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.URL.revokeObjectURL(url);
  } catch (err) {
    alert(`Export fehlgeschlagen: ${err.message}`);
  }
};

const formatDate = (dateString) => {
  if (!dateString) return 'Nie';
  const date = new Date(dateString);
  return date.toLocaleString('de-DE', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  });
};

const formatDateShort = (dateString) => {
  if (!dateString) return '';
  const date = new Date(dateString);
  return date.toLocaleString('de-DE', {
    day: '2-digit',
    month: '2-digit',
    hour: '2-digit',
    minute: '2-digit'
  });
};

onMounted(() => {
  loadPlaylistDetails();
  fetchVideos();
  fetchLogs();
});
</script>
