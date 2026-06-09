<template>
  <div class="space-y-6">
    <div class="flex items-center justify-between">
      <div>
        <h1 class="text-3xl font-extrabold text-white tracking-tight font-display">Playlists</h1>
        <p class="text-slate-400 text-sm mt-1">Verwalte deine zu überwachenden YouTube-Playlists.</p>
      </div>

      <button 
        @click="openAddModal" 
        class="bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-500 hover:to-purple-500 text-white font-semibold rounded-xl px-4 py-2.5 shadow-lg shadow-indigo-600/10 transition duration-200 flex items-center gap-2 outline-none"
      >
        <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4" />
        </svg>
        <span>Playlist hinzufügen</span>
      </button>
    </div>

    <!-- Loading state -->
    <div v-if="loading && playlists.length === 0" class="grid grid-cols-1 md:grid-cols-2 gap-6">
      <div v-for="i in 2" :key="i" class="h-48 bg-slate-900/30 border border-slate-900 rounded-2xl animate-pulse"></div>
    </div>

    <!-- Empty State -->
    <div v-else-if="playlists.length === 0" class="flex flex-col items-center justify-center py-20 bg-slate-900/10 border border-slate-800 border-dashed rounded-3xl text-center px-4">
      <div class="w-16 h-16 bg-slate-900 rounded-2xl flex items-center justify-center text-slate-500 mb-4 shadow-inner">
        <svg xmlns="http://www.w3.org/2000/svg" class="h-8 w-8" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 13h6m-3-3v6m-9 1V7a2 2 0 012-2h6l2 2h6a2 2 0 012 2v8a2 2 0 01-2 2H5a2 2 0 01-2-2z" />
        </svg>
      </div>
      <h3 class="text-lg font-bold text-white font-display">Keine Playlists vorhanden</h3>
      <p class="text-slate-400 text-sm max-w-sm mt-1">Füge deine erste Playlist hinzu, um mit der Überwachung und dem Sichern von Metadaten zu beginnen.</p>
      <button 
        @click="openAddModal" 
        class="mt-6 px-4 py-2 bg-indigo-600 hover:bg-indigo-500 text-white text-sm font-semibold rounded-xl transition"
      >
        Erste Playlist hinzufügen
      </button>
    </div>

    <!-- Playlists Grid -->
    <div v-else class="grid grid-cols-1 xl:grid-cols-2 gap-6">
      <div 
        v-for="playlist in playlists" 
        :key="playlist.id" 
        class="glass-card p-6 rounded-2xl flex flex-col justify-between"
      >
        <div>
          <!-- Title & External URL Link -->
          <div class="flex items-start justify-between gap-4">
            <div>
              <h2 class="text-xl font-bold text-white tracking-tight font-display">{{ playlist.name }}</h2>
              <a 
                :href="playlist.url" 
                target="_blank" 
                class="text-xs text-indigo-400 hover:text-indigo-300 hover:underline flex items-center gap-1 mt-1 outline-none"
              >
                <span class="truncate max-w-xs md:max-w-sm">{{ playlist.url }}</span>
                <svg xmlns="http://www.w3.org/2000/svg" class="h-3 w-3 shrink-0" viewBox="0 0 20 20" fill="currentColor">
                  <path d="M11 3a1 1 0 100 2h2.586l-6.293 6.293a1 1 0 101.414 1.414L15 6.414V9a1 1 0 102 0V4a1 1 0 00-1-1h-5z" />
                  <path d="M5 5a2 2 0 00-2 2v8a2 2 0 002 2h8a2 2 0 002-2v-3a1 1 0 10-2 0v3H5V7h3a1 1 0 000-2H5z" />
                </svg>
              </a>
            </div>

            <!-- Status Badge -->
            <span 
              v-if="syncingIds.includes(playlist.id)"
              class="text-xs px-2.5 py-1 rounded-full font-semibold bg-indigo-500/10 text-indigo-400 border border-indigo-500/20 flex items-center gap-1.5 shrink-0"
            >
              <span class="w-2 h-2 border border-indigo-400/40 border-t-indigo-400 rounded-full animate-spin"></span>
              <span>Synchronisieren...</span>
            </span>

            <span 
              v-else-if="playlist.lastSyncStatus === true"
              class="text-xs px-2.5 py-1 rounded-full font-semibold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 flex items-center gap-1.5 shrink-0"
            >
              <span class="w-1.5 h-1.5 rounded-full bg-emerald-500"></span>
              <span>Aktiv</span>
            </span>

            <span 
              v-else-if="playlist.lastSyncStatus === false"
              @click="showErrorAlert(playlist)"
              class="text-xs px-2.5 py-1 rounded-full font-semibold bg-rose-500/10 text-rose-400 border border-rose-500/20 flex items-center gap-1.5 cursor-pointer hover:bg-rose-500/20 transition shrink-0"
              title="Klicke für Details"
            >
              <span class="w-1.5 h-1.5 rounded-full bg-rose-500"></span>
              <span>Fehler</span>
            </span>

            <span 
              v-else
              class="text-xs px-2.5 py-1 rounded-full font-semibold bg-slate-800 text-slate-400 border border-slate-700 flex items-center gap-1.5 shrink-0"
            >
              <span class="w-1.5 h-1.5 rounded-full bg-slate-500"></span>
              <span>Ausstehend</span>
            </span>
          </div>

          <!-- Video Counts & Meta Info -->
          <div class="grid grid-cols-3 gap-4 my-6 bg-slate-950/40 border border-slate-900 rounded-xl p-4 text-center">
            <div>
              <div class="text-lg font-bold text-white font-display">{{ playlist.totalVideos }}</div>
              <div class="text-[10px] text-slate-400 font-semibold uppercase tracking-wider mt-0.5">Videos</div>
            </div>
            <div>
              <div class="text-lg font-bold font-display" :class="playlist.missingVideos > 0 ? 'text-rose-400' : 'text-white'">
                {{ playlist.missingVideos }}
              </div>
              <div class="text-[10px] text-slate-400 font-semibold uppercase tracking-wider mt-0.5">Entfernt</div>
            </div>
            <div>
              <div class="text-xs font-bold text-white font-display truncate pt-1">{{ formatInterval(playlist.cronExpressionOrInterval) }}</div>
              <div class="text-[10px] text-slate-400 font-semibold uppercase tracking-wider mt-1">Intervall</div>
            </div>
          </div>
        </div>

        <div>
          <!-- Last Checked Timestamp -->
          <div class="flex items-center gap-2 text-xs text-slate-500 border-t border-slate-900/60 pt-4 mb-4">
            <span>Zuletzt geprüft:</span>
            <span class="font-medium text-slate-400">{{ formatLastChecked(playlist.lastChecked) }}</span>
          </div>

          <!-- Action Buttons -->
          <div class="flex flex-wrap gap-2">
            <!-- View detail -->
            <button 
              @click="$emit('viewPlaylist', playlist.id)" 
              class="flex-1 bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-300 text-xs font-bold rounded-lg py-2.5 transition duration-150"
            >
              Details
            </button>

            <!-- Sync manual -->
            <button 
              @click="syncPlaylist(playlist)" 
              class="flex-1 bg-indigo-600/10 hover:bg-indigo-600/20 border border-indigo-500/20 text-indigo-400 text-xs font-bold rounded-lg py-2.5 transition duration-150 flex items-center justify-center gap-1.5"
              :disabled="syncingIds.includes(playlist.id)"
            >
              <svg xmlns="http://www.w3.org/2000/svg" class="h-3.5 w-3.5" :class="{ 'animate-spin': syncingIds.includes(playlist.id) }" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 4v5h5M20 20v-5h-5" />
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M20.49 9A9 9 0 0 0 5.64 5.64L4 4m16 16l-1.64-1.64A9 9 0 0 1 3.51 15" />
              </svg>
              <span>Sync</span>
            </button>

            <!-- Edit -->
            <button 
              @click="openEditModal(playlist.id)" 
              class="px-3 bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-400 hover:text-white rounded-lg py-2.5 transition"
            >
              <svg xmlns="http://www.w3.org/2000/svg" class="h-3.5 w-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15.232 5.232l3.536 3.536m-2.036-5.036a2.5 2.5 0 113.536 3.536L6.5 21.036H3v-3.572L16.732 3.732z" />
              </svg>
            </button>

            <!-- Delete -->
            <button 
              @click="deletePlaylist(playlist)" 
              class="px-3 bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-500 hover:text-rose-400 rounded-lg py-2.5 transition"
            >
              <svg xmlns="http://www.w3.org/2000/svg" class="h-3.5 w-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
              </svg>
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- Modals -->
    <PlaylistModal 
      :is-open="isModalOpen" 
      :playlist-id="selectedPlaylistId" 
      @close="closeModal" 
      @saved="loadPlaylists" 
    />
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue';
import { apiFetch } from '../api';
import PlaylistModal from '../components/PlaylistModal.vue';

const emit = defineEmits(['viewPlaylist']);

const playlists = ref([]);
const loading = ref(false);
const syncingIds = ref([]);

// Modal control
const isModalOpen = ref(false);
const selectedPlaylistId = ref(null);

const loadPlaylists = async () => {
  loading.value = true;
  try {
    playlists.value = await apiFetch('/playlists');
  } catch (err) {
    console.error('Failed to load playlists:', err);
  } finally {
    loading.value = false;
  }
};

const openAddModal = () => {
  selectedPlaylistId.value = null;
  isModalOpen.value = true;
};

const openEditModal = (id) => {
  selectedPlaylistId.value = id;
  isModalOpen.value = true;
};

const closeModal = () => {
  isModalOpen.value = false;
};

const syncPlaylist = async (playlist) => {
  if (syncingIds.value.includes(playlist.id)) return;
  syncingIds.value.push(playlist.id);

  try {
    const updatedPlaylist = await apiFetch(`/playlists/${playlist.id}/sync`, {
      method: 'POST'
    });
    
    // Update local playlist state
    const index = playlists.value.findIndex(p => p.id === playlist.id);
    if (index !== -1) {
      playlists.value[index] = updatedPlaylist;
    }
  } catch (err) {
    alert(`Fehler beim Synchronisieren von '${playlist.name}':\n${err.message}`);
    // Reload playlists to refresh error status
    await loadPlaylists();
  } finally {
    syncingIds.value = syncingIds.value.filter(id => id !== playlist.id);
  }
};

const deletePlaylist = async (playlist) => {
  if (confirm(`Möchtest du die Playlist '${playlist.name}' wirklich löschen? Alle zugehörigen Verläufe gehen verloren.`)) {
    try {
      await apiFetch(`/playlists/${playlist.id}`, {
        method: 'DELETE'
      });
      await loadPlaylists();
    } catch (err) {
      alert(`Fehler beim Löschen: ${err.message}`);
    }
  }
};

const showErrorAlert = (playlist) => {
  alert(`Synchronisationsfehler in '${playlist.name}':\n\n${playlist.lastSyncError || 'Unbekannter Fehler'}`);
};

const formatInterval = (val) => {
  if (val === '60') return 'Stündlich';
  if (val === '360') return 'Alle 6 Std.';
  if (val === '1440') return 'Täglich';
  if (val === '10080') return 'Wöchentlich';
  if (parseInt(val)) return `${val} Min.`;
  return 'Cron-Ausdr.';
};

const formatLastChecked = (dateString) => {
  if (!dateString) return 'Nie';
  const date = new Date(dateString);
  return date.toLocaleString('de-DE', {
    day: '2-digit',
    month: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit'
  });
};

onMounted(() => {
  loadPlaylists();
});
</script>
