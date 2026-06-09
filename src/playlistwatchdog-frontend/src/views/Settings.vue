<template>
  <div class="space-y-8">
    <div>
      <h1 class="text-3xl font-extrabold text-white tracking-tight font-display">System-Einstellungen</h1>
      <p class="text-slate-400 text-sm mt-1">Status von yt-dlp einsehen, updaten und Systemkonfigurationen verwalten.</p>
    </div>

    <div class="grid grid-cols-1 lg:grid-cols-2 gap-8">
      
      <!-- yt-dlp Status & Update -->
      <div class="glass-card p-6 rounded-2xl space-y-6">
        <h2 class="text-xl font-bold text-white tracking-tight font-display">yt-dlp Management</h2>
        
        <div class="space-y-4">
          <div class="bg-slate-950/40 border border-slate-900 rounded-xl p-4 space-y-3">
            <div class="flex justify-between items-center text-xs">
              <span class="text-slate-400">Installierte Version:</span>
              <span class="text-white font-bold px-2 py-0.5 bg-slate-800 rounded">{{ systemStatus.ytdlpVersion || 'Lade...' }}</span>
            </div>
            <div class="flex justify-between items-center text-xs">
              <span class="text-slate-400">Automatisches Update (täglich):</span>
              <span class="font-semibold" :class="systemStatus.autoUpdateEnabled ? 'text-emerald-400' : 'text-slate-400'">
                {{ systemStatus.autoUpdateEnabled ? 'Aktiviert' : 'Deaktiviert' }}
              </span>
            </div>
          </div>

          <p class="text-xs text-slate-400 leading-relaxed">
            Über den untenstehenden Button kannst du ein manuelles Update von yt-dlp anstoßen. Der Befehl wird direkt auf dem Server ausgeführt und die Log-Ausgabe wird unten angezeigt.
          </p>

          <button 
            @click="runYtdlpUpdate" 
            class="w-full bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-500 hover:to-purple-500 text-white font-semibold rounded-xl py-3 shadow-lg shadow-indigo-600/10 transition duration-200 flex items-center justify-center gap-2 outline-none"
            :disabled="updating"
          >
            <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" :class="{ 'animate-spin': updating }" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 1121.228 9H18.004" />
            </svg>
            <span>yt-dlp aktualisieren</span>
          </button>
        </div>

        <!-- Terminal Logs Output -->
        <div v-if="updateLogs || updating" class="space-y-2">
          <label class="block text-[10px] font-semibold text-slate-400 uppercase tracking-widest">Update-Ausgabe (Terminal Log)</label>
          <div class="bg-slate-950 font-mono text-xs text-slate-300 p-4 rounded-xl border border-slate-900 overflow-x-auto max-h-48 overflow-y-auto whitespace-pre-wrap">
            <span v-if="updating && !updateLogs" class="text-indigo-400 animate-pulse">Starte Update-Prozess (yt-dlp -U)...</span>
            <span>{{ updateLogs }}</span>
          </div>
        </div>
      </div>

      <!-- Notification Tester -->
      <div class="glass-card p-6 rounded-2xl space-y-6">
        <h2 class="text-xl font-bold text-white tracking-tight font-display">Kanal-Test-Konsole</h2>
        <p class="text-xs text-slate-400 leading-relaxed">
          Hier kannst du die Benachrichtigungs-Kanäle testen, indem du einen Nachrichtentyp auswählst und eine Webhook-URL eingibst. Das System sendet eine Testnachricht an die angegebene Adresse.
        </p>

        <form @submit.prevent="sendTest" class="space-y-4">
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div class="sm:col-span-1">
              <label for="test-type" class="block text-[10px] font-semibold text-slate-400 uppercase tracking-widest mb-1.5">Kanaltyp</label>
              <select 
                id="test-type" 
                v-model="testForm.type" 
                class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 text-white text-xs rounded-xl px-3 py-2.5 outline-none transition"
              >
                <option :value="0">Discord</option>
                <option :value="1">ntfy</option>
                <option :value="2">Webhook (Generic)</option>
              </select>
            </div>
            
            <div class="sm:col-span-2">
              <label for="test-url" class="block text-[10px] font-semibold text-slate-400 uppercase tracking-widest mb-1.5">Webhook/Server URL</label>
              <input 
                id="test-url" 
                v-model="testForm.webhookUrl" 
                type="url" 
                required 
                placeholder="https://..."
                class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 text-white text-xs rounded-xl px-3 py-2.5 outline-none transition"
              />
            </div>
          </div>

          <div v-if="testError" class="bg-rose-500/10 border border-rose-500/20 text-rose-400 px-4 py-3 rounded-xl text-xs">
            {{ testError }}
          </div>

          <div v-if="testSuccess" class="bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 px-4 py-3 rounded-xl text-xs">
            {{ testSuccess }}
          </div>

          <button 
            type="submit" 
            class="w-full bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-300 font-semibold rounded-xl py-3 transition duration-200 flex items-center justify-center gap-2 outline-none"
            :disabled="testing"
          >
            <span v-if="testing" class="w-4 h-4 border-2 border-slate-400/30 border-t-slate-400 rounded-full animate-spin"></span>
            <span>Test-Benachrichtigung senden</span>
          </button>
        </form>
      </div>

    </div>

    <!-- Security Information -->
    <div class="glass-card p-6 rounded-2xl max-w-lg">
      <h2 class="text-lg font-bold text-white tracking-tight font-display mb-4">Sicherheitseinstellungen</h2>
      <div class="space-y-3 text-xs">
        <div class="flex justify-between py-2 border-b border-slate-900">
          <span class="text-slate-400">Authentifizierungsschutz:</span>
          <span class="font-bold" :class="systemStatus.securityEnabled ? 'text-indigo-400' : 'text-slate-500'">
            {{ systemStatus.securityEnabled ? 'Aktiv (SECURITY_ENABLED=true)' : 'Deaktiviert (Öffentlicher Zugriff)' }}
          </span>
        </div>
        <p class="text-slate-500 text-[10px] leading-relaxed pt-2">
          Diese Einstellungen werden beim Starten des Docker-Containers über Umgebungsvariablen geladen und können nicht zur Laufzeit verändert werden.
        </p>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue';
import { apiFetch } from '../api';

const systemStatus = ref({
  ytdlpVersion: '',
  autoUpdateEnabled: false,
  securityEnabled: false
});

const updating = ref(false);
const updateLogs = ref('');

const testing = ref(false);
const testSuccess = ref('');
const testError = ref('');

const testForm = reactive({
  type: 0,
  webhookUrl: ''
});

const fetchStatus = async () => {
  try {
    const data = await apiFetch('/system/status');
    systemStatus.value = data || {};
  } catch (err) {
    console.error('Failed to load system status:', err);
  }
};

const runYtdlpUpdate = async () => {
  updating.value = true;
  updateLogs.value = '';
  try {
    const result = await apiFetch('/system/ytdlp/update', {
      method: 'POST'
    });
    updateLogs.value = result.logs || 'Befehl ausgeführt, keine Log-Ausgabe empfangen.';
    await fetchStatus(); // Refresh installed version
  } catch (err) {
    updateLogs.value = `Fehler bei der Aktualisierung: ${err.message}`;
  } finally {
    updating.value = false;
  }
};

const sendTest = async () => {
  testing.value = true;
  testSuccess.value = '';
  testError.value = '';

  try {
    await apiFetch('/system/test-notification', {
      method: 'POST',
      body: testForm
    });
    testSuccess.value = 'Test-Benachrichtigung erfolgreich gesendet!';
  } catch (err) {
    testError.value = `Fehler: ${err.message}`;
  } finally {
    testing.value = false;
  }
};

onMounted(() => {
  fetchStatus();
});
</script>
