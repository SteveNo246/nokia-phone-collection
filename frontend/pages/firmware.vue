<script setup lang="ts">
  import { useI18n } from "vue-i18n";
  import BaseContainer from "@/components/Base/Container.vue";
  import BaseCard from "@/components/Base/Card.vue";
  import Subtitle from "~/components/global/Subtitle.vue";
  import { Input } from "~/components/ui/input";
  import { Button } from "~/components/ui/button";
  import { Badge } from "~/components/ui/badge";

  definePageMeta({
    middleware: ["auth"],
  });

  const { t } = useI18n();
  useHead({
    title: "HomeBox | " + t("firmware.title"),
  });

  interface FirmwareEntry {
    id: number;
    type: string;
    code: string;
    description: string;
  }

  const firmwareData = ref<FirmwareEntry[]>([]);
  const searchQuery = ref("");
  const typeFilter = ref("");
  const loading = ref(true);

  const uniqueTypes = computed(() => {
    const types = new Set(firmwareData.value.map(f => f.type).filter(Boolean));
    return Array.from(types).sort();
  });

  const filteredFirmware = computed(() => {
    let result = firmwareData.value;

    if (typeFilter.value) {
      result = result.filter(f => f.type === typeFilter.value);
    }

    if (searchQuery.value) {
      const q = searchQuery.value.toLowerCase();
      result = result.filter(
        f =>
          f.type.toLowerCase().includes(q) ||
          f.code.toLowerCase().includes(q) ||
          f.description.toLowerCase().includes(q)
      );
    }

    return result;
  });

  onMounted(async () => {
    try {
      const resp = await fetch("/api/firmware.json");
      if (resp.ok) {
        firmwareData.value = await resp.json();
      }
    } catch {
      // fallback: try loading from public directory
      try {
        const resp2 = await fetch("/firmware-data.json");
        if (resp2.ok) {
          firmwareData.value = await resp2.json();
        }
      } catch {
        console.error("Failed to load firmware data");
      }
    } finally {
      loading.value = false;
    }
  });
</script>

<template>
  <div>
    <BaseContainer class="flex flex-col gap-4">
      <section>
        <Subtitle>{{ $t("firmware.title") }}</Subtitle>
        <p class="ml-2 text-sm text-muted-foreground">{{ $t("firmware.subtitle") }}</p>
      </section>

      <section class="flex flex-col gap-3 sm:flex-row sm:items-center">
        <Input
          v-model="searchQuery"
          :placeholder="$t('firmware.search_placeholder')"
          class="max-w-sm"
        />
        <select
          v-model="typeFilter"
          class="h-9 rounded-md border border-input bg-background px-3 text-sm ring-offset-background focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          <option value="">{{ $t("firmware.all_types") }}</option>
          <option v-for="tp in uniqueTypes" :key="tp" :value="tp">{{ tp }}</option>
        </select>
        <Badge variant="secondary" class="ml-auto self-center">
          {{ filteredFirmware.length }} / {{ firmwareData.length }}
        </Badge>
      </section>

      <section>
        <p v-if="loading" class="ml-2 text-sm">{{ $t("global.loading") }}</p>
        <p v-else-if="filteredFirmware.length === 0" class="ml-2 text-sm">
          {{ $t("firmware.no_results") }}
        </p>
        <BaseCard v-else>
          <div class="overflow-x-auto">
            <table class="w-full text-left text-sm">
              <thead>
                <tr class="border-b border-border">
                  <th class="px-4 py-2 font-medium">{{ $t("firmware.col_type") }}</th>
                  <th class="px-4 py-2 font-medium">{{ $t("firmware.col_code") }}</th>
                  <th class="px-4 py-2 font-medium">{{ $t("firmware.col_description") }}</th>
                </tr>
              </thead>
              <tbody>
                <tr
                  v-for="fw in filteredFirmware.slice(0, 200)"
                  :key="fw.id"
                  class="border-b border-border/50 hover:bg-accent/50"
                >
                  <td class="px-4 py-2 font-mono text-xs">{{ fw.type }}</td>
                  <td class="px-4 py-2 font-mono text-xs">{{ fw.code }}</td>
                  <td class="px-4 py-2">{{ fw.description }}</td>
                </tr>
              </tbody>
            </table>
            <p v-if="filteredFirmware.length > 200" class="px-4 py-2 text-center text-xs text-muted-foreground">
              {{ $t("firmware.showing_first_200", { total: filteredFirmware.length }) }}
            </p>
          </div>
        </BaseCard>
      </section>
    </BaseContainer>
  </div>
</template>
