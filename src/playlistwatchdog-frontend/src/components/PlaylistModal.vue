<template>
  <div v-if="isOpen" class="fixed inset-0 bg-slate-950/80 backdrop-blur-sm z-50 flex items-center justify-center p-4 overflow-y-auto">
    <div class="w-full max-w-2xl bg-slate-900 border border-slate-800 rounded-2xl glass glow-indigo shadow-2xl relative overflow-hidden my-8">
      
      <!-- Top header -->
      <div class="flex items-center justify-between border-b border-slate-800/60 px-6 py-4">
        <h2 class="text-xl font-bold text-white font-display">
          {{ isEdit ? 'Playlist bearbeiten' : 'Playlist hinzufügen' }}
        </h2>
        <button @click="close" class="text-slate-400 hover:text-white transition">
          <svg xmlns="http://www.w3.org/2000/svg" class="h-6 w-6" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12" />
          </svg>
        </button>
      </div>

      <form @submit.prevent="handleSubmit" class="p-6 space-y-6">
        <!-- Name -->
        <div>
          <label for="modal-name" class="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-2">Playlist-Name</label>
          <input 
            id="modal-name" 
            v-model="form.name" 
            type="text" 
            required 
            placeholder="z. B. Meine Lieblingsmusik"
            class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 text-white rounded-xl px-4 py-3 outline-none transition duration-200"
          />
        </div>

        <!-- URL -->
        <div>
          <label for="modal-url" class="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-2">YouTube Playlist URL</label>
          <input 
            id="modal-url" 
            v-model="form.url" 
            type="url" 
            required 
            placeholder="https://www.youtube.com/playlist?list=..."
            class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 text-white rounded-xl px-4 py-3 outline-none transition duration-200"
          />
        </div>

        <!-- Scheduling -->
        <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div>
            <label for="modal-schedule" class="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-2">Überprüfungs-Intervall</label>
            <select 
              id="modal-schedule" 
              v-model="scheduleType" 
              class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 text-white rounded-xl px-4 py-3 outline-none transition duration-200"
            >
              <option value="60">Stündlich</option>
              <option value="360">Alle 6 Stunden</option>
              <option value="1440">Täglich (nachts)</option>
              <option value="10080">Wöchentlich</option>
              <option value="custom_minutes">Benutzerdefiniert (in Minuten)</option>
              <option value="cron">Erweiterter Cron-Ausdruck</option>
            </select>
          </div>

          <!-- Custom Minutes Field -->
          <div v-if="scheduleType === 'custom_minutes'">
            <label for="modal-custom-min" class="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-2">Minuten</label>
            <input 
              id="modal-custom-min" 
              v-model.number="customMinutes" 
              type="number" 
              min="1" 
              required
              class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 text-white rounded-xl px-4 py-3 outline-none transition duration-200"
            />
          </div>

          <!-- Custom Cron Field -->
          <div v-if="scheduleType === 'cron'">
            <label for="modal-cron" class="block text-xs font-semibold text-slate-300 uppercase tracking-wider mb-2">Cron-Ausdruck (Standard 5-Felder)</label>
            <input 
              id="modal-cron" 
              v-model="customCron" 
              type="text" 
              required 
              placeholder="e.g. 0 2 * * *"
              class="w-full bg-slate-950/60 border border-slate-800 hover:border-slate-700 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 text-white rounded-xl px-4 py-3 outline-none transition duration-200"
            />
          </div>
        </div>

        <!-- Notification Channels -->
        <div>
          <div class="flex items-center justify-between mb-3">
            <label class="block text-xs font-semibold text-slate-300 uppercase tracking-wider">Benachrichtigungs-Kanäle</label>
            <button 
              type="button" 
              @click="addChannel" 
              class="text-xs text-indigo-400 hover:text-indigo-300 font-semibold flex items-center gap-1 transition"
            >
              <span>+ Hinzufügen</span>
            </button>
          </div>

          <div v-if="form.notificationChannels.length === 0" class="text-xs text-slate-500 bg-slate-950/40 p-4 rounded-xl text-center border border-slate-900 border-dashed">
            Keine Kanäle konfiguriert. Du wirst bei Änderungen nicht benachrichtigt.
          </div>

          <div v-else class="space-y-4">
            <div 
              v-for="(channel, index) in form.notificationChannels" 
              :key="index"
              class="bg-slate-950/40 border border-slate-800 p-4 rounded-xl space-y-3"
            >
              <div class="flex items-center justify-between gap-4">
                <div class="w-1/3">
                  <select 
                    v-model="channel.type" 
                    class="w-full bg-slate-900 border border-slate-800 text-white text-xs rounded-lg px-3 py-2 outline-none"
                  >
                    <option :value="0">Discord</option>
                    <option :value="1">ntfy</option>
                    <option :value="2">Webhook (Generic)</option>
                  </select>
                </div>
                
                <div class="flex-1">
                  <input 
                    v-model="channel.webhookUrl" 
                    type="url" 
                    required 
                    placeholder="https://..."
                    class="w-full bg-slate-900 border border-slate-800 text-white text-xs rounded-lg px-3 py-2 outline-none"
                  />
                </div>

                <div class="flex items-center gap-2">
                  <button 
                    type="button" 
                    @click="testChannel(channel)" 
                    class="text-xs text-indigo-400 hover:text-indigo-300 font-medium px-2 py-1 bg-indigo-500/10 rounded border border-indigo-500/20 transition flex items-center gap-1"
                    :disabled="testingIndex === index"
                  >
                    <span v-if="testingIndex === index" class="w-3.5 h-3.5 border border-indigo-400/30 border-t-indigo-400 rounded-full animate-spin"></span>
                    <span>Test</span>
                  </button>
                  
                  <button 
                    type="button" 
                    @click="removeChannel(index)" 
                    class="text-slate-500 hover:text-rose-400 transition"
                  >
                    <svg xmlns="http://www.w3.org/2000/svg" class="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                    </svg>
                  </button>
                </div>
              </div>
            </div>
          </div>
        </div>

        <div v-if="error" class="bg-rose-500/10 border border-rose-500/20 text-rose-400 px-4 py-3 rounded-xl text-sm">
          {{ error }}
        </div>

        <div v-if="testMessage" class="bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 px-4 py-3 rounded-xl text-sm">
          {{ testMessage }}
        </div>

        <!-- Footer actions -->
        <div class="flex justify-end gap-3 pt-4 border-t border-slate-800/60">
          <button 
            type="button" 
            @click="close" 
            class="px-5 py-2.5 bg-slate-800 hover:bg-slate-700 text-slate-300 rounded-xl text-sm font-semibold transition"
          >
            Abbrechen
          </button>
          
          <button 
            type="submit" 
            class="px-5 py-2.5 bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-500 hover:to-purple-500 text-white rounded-xl text-sm font-semibold shadow-lg shadow-indigo-600/10 transition flex items-center gap-2"
            :disabled="saving"
          >
            <span v-if="saving" class="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin"></span>
            <span>Speichern</span>
          </button>
        </div>
      </form>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, watch } from 'vue';
import { apiFetch } from '../api';

const props = defineProps({
  isOpen: Boolean,
  playlistId: String
});

const emit = defineEmits(['close', 'saved']);

const isEdit = ref(false);
const saving = ref(false);
const error = ref('');
const testMessage = ref('');
const testingIndex = ref(-1);

const scheduleType = ref('60');
const customMinutes = ref(30);
const customCron = ref('0 2 * * *');

const form = reactive({
  name: '',
  url: '',
  cronExpressionOrInterval: '60',
  notificationChannels: []
});

watch(() => props.isOpen, async (newVal) => {
  if (newVal) {
    resetForm();
    if (props.playlistId) {
      isEdit.value = true;
      await loadPlaylist(props.playlistId);
    } else {
      isEdit.value = false;
    }
  }
});

const resetForm = () => {
  form.name = '';
  form.url = '';
  form.cronExpressionOrInterval = '60';
  form.notificationChannels = [];
  scheduleType.value = '60';
  customMinutes.value = 30;
  customCron.value = '0 2 * * *';
  error.value = '';
  testMessage.value = '';
  testingIndex.value = -1;
};

const loadPlaylist = async (id) => {
  try {
    const data = await apiFetch(`/playlists/${id}`);
    form.name = data.name;
    form.url = data.url;
    form.cronExpressionOrInterval = data.cronExpressionOrInterval;
    form.notificationChannels = data.notificationChannels || [];

    // Determine schedule picker values
    const interval = data.cronExpressionOrInterval;
    if (['60', '360', '1440', '10080'].includes(interval)) {
      scheduleType.value = interval;
    } else if (parseInt(interval)) {
      scheduleType.value = 'custom_minutes';
      customMinutes.value = parseInt(interval);
    } else {
      scheduleType.value = 'cron';
      customCron.value = interval;
    }
  } catch (err) {
    error.value = 'Fehler beim Laden der Playlist-Details';
  }
};

const addChannel = () => {
  form.notificationChannels.push({
    type: 0, // Discord
    webhookUrl: ''
  });
};

const removeChannel = (index) => {
  form.notificationChannels.splice(index, 1);
};

const testChannel = async (channel) => {
  testMessage.value = '';
  error.value = '';
  const index = form.notificationChannels.indexOf(channel);
  testingIndex.value = index;

  try {
    await apiFetch('/system/test-notification', {
      method: 'POST',
      body: {
        type: channel.type,
        webhookUrl: channel.webhookUrl
      }
    });
    testMessage.value = 'Test-Benachrichtigung erfolgreich gesendet!';
  } catch (err) {
    error.value = `Fehler beim Test: ${err.message}`;
  } finally {
    testingIndex.value = -1;
  }
};

const handleSubmit = async () => {
  saving.value = true;
  error.value = '';
  testMessage.value = '';

  // Construct interval configuration based on scheduleType
  if (scheduleType.value === 'custom_minutes') {
    form.cronExpressionOrInterval = String(customMinutes.value);
  } else if (scheduleType.value === 'cron') {
    form.cronExpressionOrInterval = customCron.value;
  } else {
    form.cronExpressionOrInterval = scheduleType.value;
  }

  try {
    if (isEdit.value) {
      await apiFetch(`/playlists/${props.playlistId}`, {
        method: 'PUT',
        body: form
      });
    } else {
      await apiFetch('/playlists', {
        method: 'POST',
        body: form
      });
    }
    emit('saved');
    close();
  } catch (err) {
    error.value = err.message || 'Speichern fehlgeschlagen';
  } finally {
    saving.value = false;
  }
};

const close = () => {
  emit('close');
};
</script>
