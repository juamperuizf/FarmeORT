import { Component, computed, input, output } from '@angular/core';
import { RoundResponse } from '../models/tournament.model';

interface PlacedMatch {
  id: string;
  roundNumber: number;
  playerA: string;
  playerB: string;
  winner: string | null;
  unresolvedLabel: string;
  x: number;
  y: number;
  label: string;
}

interface RoundHeader {
  label: string;
  x: number;
}

interface BracketLayout {
  width: number;
  height: number;
  headers: RoundHeader[];
  matches: PlacedMatch[];
  connectors: string[];
}

const cardWidth = 180;
const cardHeight = 56;
const columnGap = 64;
const rowGap = 14;
const headerHeight = 28;

function buildLayout(rounds: RoundResponse[]): BracketLayout {
  const headers: RoundHeader[] = [];
  const matches: PlacedMatch[] = [];
  const connectors: string[] = [];
  let previous: PlacedMatch[] = [];

  rounds.forEach((round, roundIndex) => {
    const x = roundIndex * (cardWidth + columnGap);
    headers.push({ label: `Ronda ${round.number}`, x });

    const wanted = round.battles.map((battle, index) => {
      const sources = previous.filter(
        (source) =>
          source.winner !== null &&
          (source.winner === battle.playerANickname || source.winner === battle.playerBNickname),
      );
      const y = sources.length
        ? sources.reduce((total, source) => total + source.y, 0) / sources.length
        : headerHeight + index * (cardHeight + rowGap);
      return { battle, sources, y };
    });

    let lastBottom = headerHeight - rowGap;
    const placed = wanted
      .sort((first, second) => first.y - second.y)
      .map(({ battle, sources, y }) => {
        const top = Math.max(y, lastBottom + rowGap);
        lastBottom = top + cardHeight;
        const unresolvedLabel = battle.status === 'Cancelled' ? 'Cancelada' : 'Pendiente';
        const match: PlacedMatch = {
          id: battle.id,
          roundNumber: round.number,
          playerA: battle.playerANickname,
          playerB: battle.playerBNickname,
          winner: battle.winnerNickname,
          unresolvedLabel,
          x,
          y: top,
          label: `Ronda ${round.number}: ${battle.playerANickname} contra ${battle.playerBNickname}, ${
            battle.winnerNickname ? `ganó ${battle.winnerNickname}` : unresolvedLabel
          }`,
        };
        sources.forEach((source) => {
          const startX = source.x + cardWidth;
          const startY = source.y + cardHeight / 2;
          const middleX = startX + columnGap / 2;
          connectors.push(`M${startX} ${startY} H${middleX} V${top + cardHeight / 2} H${x}`);
        });
        return match;
      });

    matches.push(...placed);
    previous = placed;
  });

  return {
    width: rounds.length * (cardWidth + columnGap) - columnGap,
    height: matches.reduce((bottom, match) => Math.max(bottom, match.y + cardHeight), 0) + 8,
    headers,
    matches,
    connectors,
  };
}

@Component({
  selector: 'app-tournament-bracket',
  templateUrl: './tournament-bracket.component.html',
  styleUrl: './tournament-bracket.component.css',
})
export class TournamentBracketComponent {
  readonly rounds = input.required<RoundResponse[]>();
  readonly battleSelected = output<string>();

  protected readonly layout = computed(() => buildLayout(this.rounds()));
}
