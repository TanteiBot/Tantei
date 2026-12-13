<script setup lang="ts">
import { computed } from "vue";
import { useRoute } from "vue-router";

import { useAuth, signIn } from "@/api/auth";
import { useGetSiteConfig } from "@/api/gen/hooks/config";
import { useGetInvitableGuilds, useGetManageableGuilds } from "@/api/gen/hooks/guilds";
import InviteGuilds from "@/components/InviteGuilds.vue";
import SignedInUserCard from "@/components/SignedInUserCard.vue";
import type { TranslationKey } from "@/i18n/strict";

const route = useRoute();
const { user, isSignedIn, isLoading } = useAuth();

const inviteErrorKey = computed<TranslationKey | null>(() => {
  switch (route.query["inviteError"]) {
    case "forbidden":
      return "invite.error.forbidden";
    case "not-invitable":
      return "invite.error.notInvitable";
    case "reauth-required":
      return "invite.error.reauthRequired";
    case "discord-unavailable":
      return "invite.error.discordUnavailable";
    default:
      return null;
  }
});

const { data: guilds } = useGetManageableGuilds({ query: { enabled: isSignedIn } });
const { data: invitable } = useGetInvitableGuilds({ query: { enabled: isSignedIn } });
const { data: siteConfig } = useGetSiteConfig();
</script>

<template>
  <div class="flex flex-col gap-6">
    <h1 class="text-highlighted text-2xl font-bold">{{ $tStrict("me.title") }}</h1>

    <USkeleton v-if="isLoading" class="h-32 w-full" />

    <UCard v-else-if="!user">
      <template #header>
        <h2 class="text-highlighted text-lg font-semibold">
          {{ $tStrict("me.signInPrompt.title") }}
        </h2>
      </template>

      <p class="text-muted mb-4">{{ $tStrict("me.signInPrompt.description") }}</p>

      <UButton icon="i-lucide-log-in" color="primary" @click="signIn($route.fullPath)">
        {{ $tStrict("auth.signIn") }}
      </UButton>
    </UCard>

    <template v-else>
      <SignedInUserCard :user="user" />

      <UCard>
        <template #header>
          <h2 class="text-highlighted text-lg font-semibold">
            {{ $tStrict("me.guilds.title") }}
          </h2>
        </template>

        <ul v-if="guilds && guilds.length > 0" class="flex flex-col gap-3">
          <li v-for="guild in guilds" :key="guild.guildId" class="flex items-center gap-3">
            <UAvatar :src="guild.iconUrl ?? undefined" :alt="guild.name" size="sm" />
            <span class="text-highlighted">{{ guild.name }}</span>
          </li>
        </ul>

        <p v-else class="text-muted text-sm">{{ $tStrict("me.guilds.empty") }}</p>
      </UCard>

      <UAlert
        v-if="inviteErrorKey"
        color="error"
        variant="subtle"
        icon="i-lucide-triangle-alert"
        :title="$tStrict('common.error.title')"
        :description="$tStrict(inviteErrorKey)"
      />

      <InviteGuilds
        v-if="siteConfig && invitable"
        :mode="siteConfig.inviteMode"
        :eligibility="invitable.eligibility"
        :guilds="invitable.guilds"
      />
    </template>
  </div>
</template>
