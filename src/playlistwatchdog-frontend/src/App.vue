<template>
  <!-- Global Loading Indicator on App Startup -->
  <div v-if="authState.loading" class="fixed inset-0 bg-slate-950 flex flex-col items-center justify-center z-50">
    <div class="w-12 h-12 border-4 border-indigo-500/20 border-t-indigo-500 rounded-full animate-spin mb-4"></div>
    <div class="text-xs font-semibold text-slate-400 uppercase tracking-widest animate-pulse">Playlist Watchdog wird geladen...</div>
  </div>

  <!-- Authentication Barrier -->
  <Login v-else-if="authState.securityEnabled && !authState.isAuthenticated" />

  <!-- Main Application Layout Frame -->
  <div v-else class="min-h-screen flex flex-col md:flex-row bg-slate-950">
    
    <!-- Sidebar Navigation -->
    <aside class="w-full md:w-64 bg-slate-900/40 border-b md:border-b-0 md:border-r border-slate-900 flex flex-col justify-between shrink-0 glass relative z-30">
      <!-- Top Section -->
      <div>
        <!-- Logo / Brand Header -->
        <div class="px-6 py-6 flex items-center gap-3 border-b border-slate-900/80">
          <div class="w-8 h-8 bg-gradient-to-tr from-indigo-600 to-purple-600 rounded-xl flex items-center justify-center shadow-lg shadow-indigo-500/25">
            <!-- Watchdog Search Icon -->
            <svg xmlns="http://www.w3.org/2000/svg" class="h-4.5 w-4.5 text-white animate-pulse" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
            </svg>
          </div>
          <div>
            <h1 class="text-sm font-extrabold text-white uppercase tracking-wider font-display">Watchdog</h1>
            <span class="text-[9px] text-slate-500 font-bold uppercase tracking-widest leading-none">Playlist Guard</span>
          </div>
        </div>

        <!-- Nav Links -->
        <nav class="px-4 py-6 space-y-1">
          <!-- Dashboard link -->
          <button 
            @click="navigate('dashboard')"
            class="w-full flex items-center gap-3 px-4 py-3 rounded-xl text-sm font-semibold transition group outline-none"
            :class="currentView === 'dashboard' ? 'bg-indigo-600/10 text-indigo-400 border border-indigo-500/15' : 'text-slate-400 hover:text-slate-200 hover:bg-slate-900/30 border border-transparent'"
          >
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 6a2 2 0 012-2h2a2 2 0 012 2v4a2 2 0 01-2 2H6a2 2 0 01-2-2V6zM14 6a2 2 0 012-2h2a2 2 0 012 2v4a2 2 0 01-2 2h-2a2 2 0 01-2-2V6zM4 16a2 2 0 012-2h2a2 2 0 012 2v4a2 2 0 01-2 2H6a2 2 0 01-2-2v-4zM14 16a2 2 0 012-2h2a2 2 0 012 2v4a2 2 0 01-2 2h-2a2 2 0 01-2-2v-4z" />
            </svg>
            <span>Dashboard</span>
          </button>

          <!-- Playlists link -->
          <button 
            @click="navigate('playlists')"
            class="w-full flex items-center gap-3 px-4 py-3 rounded-xl text-sm font-semibold transition group outline-none"
            :class="['playlists', 'playlist-detail'].includes(currentView) ? 'bg-indigo-600/10 text-indigo-400 border border-indigo-500/15' : 'text-slate-400 hover:text-slate-200 hover:bg-slate-900/30 border border-transparent'"
          >
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M8 4H6a2 2 0 00-2 2v12a2 2 0 002 2h12a2 2 0 002-2V6a2 2 0 00-2-2h-2m-4-1v8m0 0l3-3m-3 3L9 8m-5 5h2.586a1 1 0 01.707.293l2.414 2.414a1 1 0 00.707.293h3.172a1 1 0 00.707-.293l2.414-2.414a1 1 0 01.707-.293H20" />
            </svg>
            <span>Playlists</span>
          </button>

          <!-- Logs link -->
          <button 
            @click="navigate('logs')"
            class="w-full flex items-center gap-3 px-4 py-3 rounded-xl text-sm font-semibold transition group outline-none"
            :class="currentView === 'logs' ? 'bg-indigo-600/10 text-indigo-400 border border-indigo-500/15' : 'text-slate-400 hover:text-slate-200 hover:bg-slate-900/30 border border-transparent'"
          >
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
            <span>Aktivitäten</span>
          </button>

          <!-- Settings link -->
          <button 
            @click="navigate('settings')"
            class="w-full flex items-center gap-3 px-4 py-3 rounded-xl text-sm font-semibold transition group outline-none"
            :class="currentView === 'settings' ? 'bg-indigo-600/10 text-indigo-400 border border-indigo-500/15' : 'text-slate-400 hover:text-slate-200 hover:bg-slate-900/30 border border-transparent'"
          >
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
            </svg>
            <span>Einstellungen</span>
          </button>
        </nav>
      </div>

      <!-- Bottom Profile / Logout Section -->
      <div v-if="authState.securityEnabled" class="p-4 border-t border-slate-900 flex flex-col gap-2">
        <div class="flex items-center gap-2 px-2 text-slate-400">
          <div class="w-2 h-2 rounded-full bg-indigo-500"></div>
          <span class="text-xs font-semibold">Eingeloggt als Admin</span>
        </div>
        <button 
          @click="handleLogout" 
          class="w-full flex items-center justify-center gap-2 bg-slate-950 hover:bg-slate-900 border border-slate-900 hover:border-slate-800 text-slate-400 hover:text-rose-400 text-xs font-semibold py-2.5 rounded-xl transition duration-150 outline-none"
        >
          <svg xmlns="http://www.w3.org/2000/svg" class="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M17 16l4-4m0 0l-4-4m4 4H7m6 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h4a3 3 0 013 3v1" />
          </svg>
          <span>Abmelden</span>
        </button>
      </div>
    </aside>

    <!-- Main Content Panel Area -->
    <main class="flex-1 p-6 md:p-10 max-w-7xl w-full mx-auto overflow-y-auto">
      
      <!-- Component view switcher -->
      <component 
        v-if="currentView !== 'playlist-detail'"
        :is="views[currentView]" 
        :key="currentView"
        @viewPlaylist="viewPlaylistDetail" 
      />
      
      <!-- Detail view loads fresh for each playlist ID -->
      <PlaylistDetail 
        v-else
        :playlist-id="activePlaylistId" 
        @back="navigate('playlists')" 
      />

    </main>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue';
import { checkAuthStatus, authState, apiFetch } from './api';
import Login from './views/Login.vue';
import Dashboard from './views/Dashboard.vue';
import Playlists from './views/Playlists.vue';
import PlaylistDetail from './views/PlaylistDetail.vue';
import Logs from './views/Logs.vue';
import Settings from './views/Settings.vue';

const currentView = ref('dashboard');
const activePlaylistId = ref(null);

const views = {
  dashboard: Dashboard,
  playlists: Playlists,
  logs: Logs,
  settings: Settings
};

const navigate = (viewName) => {
  currentView.value = viewName;
  activePlaylistId.value = null;
};

const viewPlaylistDetail = (id) => {
  activePlaylistId.value = id;
  currentView.value = 'playlist-detail';
};

const handleLogout = async () => {
  try {
    await apiFetch('/auth/logout', { method: 'POST' });
    authState.isAuthenticated = false;
  } catch (err) {
    console.error('Logout failed:', err);
  }
};

onMounted(() => {
  checkAuthStatus();
});
</script>
